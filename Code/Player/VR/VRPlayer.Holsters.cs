public sealed partial class VRPlayer
{
	/// <summary>
	/// A pouch on the body and where it sits, see <see cref="PlaceHolsters"/>. Offsets are from the body's feet in the
	/// model's units before it's sized to the player, for a right-handed player: y is mirrored for a left-handed one.
	/// </summary>
	record struct PouchSpot( HolsterKind Kind, Vector3 Offset, Rotation Rotation, float Scale );

	// The weapons hang barrel down at either hip, the ammo sits at the front of the belt on the off hand's side, the
	// grenades on the chest on that side
	static readonly Rotation HipRotation = Rotation.From( 70f, 0f, 0f );
	static readonly Rotation BeltRotation = Rotation.From( 60f, 0f, 0f );

	static readonly PouchSpot[] PouchSpots =
	{
		new( HolsterKind.Weapon, new Vector3( 1f, -11f, 36f ), HipRotation, 0.6f ),
		new( HolsterKind.Secondary, new Vector3( 1f, 11f, 36f ), HipRotation, 0.6f ),
		new( HolsterKind.Ammo, new Vector3( 7f, 6f, 37f ), BeltRotation, 0.5f ),
		new( HolsterKind.Grenade, new Vector3( 6f, 6f, 50f ), BeltRotation, 0.3f ),
	};

	readonly Dictionary<HolsterKind, VRHolster> _holsters = new();
	readonly Dictionary<HolsterKind, Transform> _pouches = new();

	/// <summary>
	/// Where a pouch is on the body as it's posed this frame, on every peer: the inventory weapon sits in the weapon
	/// pouch while it's put away, and the host hands out ammo and grenades at theirs.
	/// </summary>
	public Transform PouchTransform( HolsterKind kind ) => _pouches.TryGetValue( kind, out var transform ) ? transform : WorldTransform;

	/// <summary>
	/// Where the weapon pouch is, see <see cref="PouchTransform"/>.
	/// </summary>
	public Transform WeaponPouch => PouchTransform( HolsterKind.Weapon );

	/// <summary>
	/// The local player's pouch of this kind.
	/// </summary>
	VRHolster Holster( HolsterKind kind ) => _holsters.TryGetValue( kind, out var holster ) && holster.IsValid() ? holster : null;

	/// <summary>
	/// The bubbles on the body that keep the weapons out of the inventory, and hand out ammo and grenades, see
	/// <see cref="VRHolster"/>. Only for our own VR player, like the hands.
	/// </summary>
	void CreateHolsters()
	{
		foreach ( var spot in PouchSpots )
			_holsters[spot.Kind] = CreateHolster( spot );
	}

	VRHolster CreateHolster( PouchSpot spot )
	{
		var go = Scene.CreateObject();
		go.Name = $"{spot.Kind} Pouch";
		go.NetworkMode = NetworkMode.Never;
		go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		go.LocalScale = spot.Scale;

		var renderer = go.AddComponent<ModelRenderer>();
		renderer.Model = Model.Load( "weapons/vr/holster/holster.vmdl" );
		renderer.RenderType = ModelRenderer.ShadowRenderType.Off;
		renderer.Enabled = false;

		var holster = go.AddComponent<VRHolster>();
		holster.Kind = spot.Kind;
		holster.Owner = this;
		holster.Renderer = renderer;

		return holster;
	}

	void DestroyHolsters()
	{
		foreach ( var holster in _holsters.Values )
		{
			if ( holster.IsValid() ) holster.GameObject.Destroy();
		}

		_holsters.Clear();
	}

	/// <summary>
	/// A spot on the body as it's posed this frame. The hip goes down with the head when crouching.
	/// </summary>
	Transform BodySpot( SkinnedModelRenderer renderer, Vector3 offset, Rotation rotation )
	{
		var feet = renderer.WorldPosition;
		var height = (Head.Position.z - feet.z) / ModelEyeHeight;

		var scaled = offset * BodyScale;
		scaled.z = offset.z * height;
		if ( LeftHanded ) scaled.y = -scaled.y;

		return new Transform( feet + renderer.WorldRotation * scaled, renderer.WorldRotation * rotation );
	}

	/// <summary>
	/// Works out the pouches on the body, on every peer, then on our own machine moves the bubbles there and has them
	/// hold what they keep.
	/// </summary>
	void PlaceHolsters( SkinnedModelRenderer renderer )
	{
		foreach ( var spot in PouchSpots )
			_pouches[spot.Kind] = BodySpot( renderer, spot.Offset, spot.Rotation );

		if ( !IsLocalVR ) return;

		UpdateAmmoPouch();
		UpdateGrenadePouch();

		foreach ( var (kind, holster) in _holsters )
		{
			if ( !holster.IsValid() ) continue;

			holster.WorldTransform = _pouches[kind].WithScale( holster.WorldScale );
			holster.Follow();
		}
	}

	/// <summary>
	/// Would the pouch of this kind keep <paramref name="interactable"/>?
	/// </summary>
	internal bool PouchAccepts( HolsterKind kind, BaseGunplayInteractable interactable ) => kind switch
	{
		HolsterKind.Weapon => IsInventoryWeapon( interactable ),
		HolsterKind.Secondary => SecondaryGunInstance is { } secondary && secondary.IsValid() && interactable.GameObject.Root == secondary,
		HolsterKind.Ammo => interactable.GameObject.Root == ProvidedAmmo,
		HolsterKind.Grenade => interactable.GameObject.Root == ProvidedGrenade,
		_ => false,
	};

	/// <summary>
	/// Does letting go of <paramref name="interactable"/> in the pouch of this kind put it back into the reserve?
	/// </summary>
	internal bool PouchTakesBack( HolsterKind kind, BaseGunplayInteractable interactable ) => kind switch
	{
		HolsterKind.Ammo => VRHolster.IsAmmo( interactable ) && VRAmmo.RoundsIn( interactable.GameObject.Root ) is { Rounds: > 0 } rounds
			&& VRAmmo.TypeFor( rounds.Caliber ) is not null,
		HolsterKind.Grenade => interactable is PhysicalGrenade { PinPulled: false } && GrenadeTypeOf( interactable.GameObject.Root.PrefabInstanceSource ) >= 0,
		_ => false,
	};

	/// <summary>
	/// A hand took what was in a pouch.
	/// </summary>
	internal void OnTakenFromPouch( HolsterKind kind, BaseGunplayInteractable interactable )
	{
		if ( kind == HolsterKind.Ammo ) _ammoTaken = interactable.GameObject.Root;
		if ( kind == HolsterKind.Grenade ) _grenadeTaken = interactable.GameObject.Root;
	}

	/// <summary>
	/// Puts a gunplay object let go of with a squeeze back in its pouch, or lets it fall if it doesn't fit.
	/// </summary>
	public void StowGunplay( BaseGunplayInteractable interactable )
	{
		foreach ( var holster in _holsters.Values )
		{
			if ( holster.IsValid() && holster.TryStore( interactable ) ) return;
		}
	}
}
