/// <summary>
/// A physical VR weapon in the inventory: a gun, the crowbar or the camera. It takes a slot and shows on the weapon
/// wheel like any weapon. While it's the active weapon the host spawns the physical object, <see cref="Instance"/>,
/// in its owner's weapon pouch, and gives it to them. Put away, the object goes and only what was loaded in it is
/// kept, see <see cref="PhysicalGunState"/>.
/// <para>Each physical weapon prefab has its item next to it, named the same with <c>_item</c> on the end.</para>
/// </summary>
[Title( "Physical Weapon" ), Icon( "back_hand" )]
public sealed class VRGunItem : BaseSandboxWeapon
{
	/// <summary>
	/// The physical weapon this stands for.
	/// </summary>
	[Property] public GameObject GunPrefab { get; set; }

	/// <summary>
	/// What was loaded in the gun when it was last put away, as json. Empty for one that's never been out: it spawns
	/// full.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public string State { get; private set; }

	/// <summary>
	/// The physical weapon, while this is out.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public GameObject Instance { get; private set; }

	public VRGunItem()
	{
		UsesAmmo = false;
		UsesClips = false;
	}

	// The physical weapon does all that, worked by hand
	protected override bool WantsPrimaryAttack() => false;
	protected override bool WantsSecondaryAttack() => false;
	protected override bool WantsReload() => false;

	static bool IsHost => !Networking.IsActive || Networking.IsHost;

	/// <summary>
	/// The path of the item prefab for a physical weapon prefab, if it has one.
	/// </summary>
	public static string ItemPathFor( string weaponPrefabPath )
	{
		if ( string.IsNullOrEmpty( weaponPrefabPath ) || !weaponPrefabPath.EndsWith( ".prefab" ) ) return null;
		if ( weaponPrefabPath.EndsWith( "_item.prefab" ) ) return null;

		var path = weaponPrefabPath[..^".prefab".Length] + "_item.prefab";
		return ResourceLibrary.TryGet<PrefabFile>( path, out _ ) ? path : null;
	}

	/// <summary>
	/// The item prefab for a physical weapon prefab, if it has one.
	/// </summary>
	public static GameObject ItemPrefabFor( string weaponPrefabPath ) =>
		ItemPathFor( weaponPrefabPath ) is { } path ? GameObject.GetPrefab( path ) : null;

	/// <summary>
	/// A saved loadout without the physical weapons when we're not in VR: a player who takes the headset off loses them.
	/// </summary>
	public static string FilterLoadout( string json )
	{
		if ( string.IsNullOrEmpty( json ) || VRMode.IsActive ) return json;

		var entries = Json.Deserialize<List<PlayerLoadout.LoadoutEntry>>( json );
		if ( entries is null ) return json;

		entries.RemoveAll( x => ResourceLibrary.TryGet<PrefabFile>( x.PrefabPath, out var file )
			&& GameObject.GetPrefab( file.ResourcePath )?.GetComponent<VRGunItem>( true ) is not null );

		return entries.Count > 0 ? Json.Serialize( entries ) : null;
	}

	/// <summary>
	/// The item whose physical weapon <paramref name="instance"/> is, if any.
	/// </summary>
	public static VRGunItem FindFor( GameObject instance )
	{
		if ( !instance.IsValid() ) return null;

		// Through the inventories: an item that isn't the active one is switched off, and the scene doesn't list it
		return instance.Scene.GetAllComponents<PlayerInventory>()
			.SelectMany( x => x.Weapons.OfType<VRGunItem>() )
			.FirstOrDefault( x => x.Instance == instance );
	}

	/// <summary>
	/// Takes over a physical weapon picked up from the world, rather than spawning one. Host only, before switching to
	/// this.
	/// </summary>
	public void Adopt( GameObject instance )
	{
		if ( !IsHost ) return;

		Instance = instance;
		State = null;
	}

	/// <summary>
	/// Lets go of the physical weapon, which stays in the world: dropped from the hand, or by its owner dying. Host only.
	/// </summary>
	public void Release()
	{
		if ( IsHost ) Instance = null;
	}

	VRPlayer HoldingPlayer => VRPlayer.Get( GetComponentInParent<Player>( true ) );

	protected override void OnEquipped()
	{
		base.OnEquipped();
		if ( !IsHost ) return;

		// Taken from the other hip: it's the main weapon now, already out
		HoldingPlayer?.HostOnGunEquipped( this );
		SpawnInstance();
	}

	protected override void OnHolstered()
	{
		base.OnHolstered();
		if ( !IsHost ) return;

		// Out, it moves to the other hip as the second weapon, see VRPlayer.SecondaryItem
		if ( Instance.IsValid() && HoldingPlayer is { } holder ) holder.HostOnGunHolstered( this );
		else StoreInstance();
	}

	public override void OnPlayerDeath( PlayerDiedParams args )
	{
		// The weapons that are out fall with the body, the rest stay with the inventory
		Release();
		HoldingPlayer?.SecondaryItem?.Release();
	}

	protected override void OnDestroy()
	{
		if ( Game.IsPlaying && IsHost ) StoreInstance();

		base.OnDestroy();
	}

	void SpawnInstance()
	{
		if ( Instance.IsValid() || GunPrefab is null ) return;

		var player = GetComponentInParent<Player>( true );
		if ( !player.IsValid() ) return;

		var at = VRPlayer.Get( player ) is { } vr ? vr.WeaponPouch : player.WorldTransform;
		var go = GunPrefab.Clone( at.WithScale( 1f ) );
		go.Tags.Add( "removable" );

		var owner = player.Network.Owner;
		if ( go.GetComponent<PhysicalGun>() is { } gun )
		{
			// Never out before: it comes full, with a few reloads for the ammo pouch
			if ( !string.IsNullOrEmpty( State ) )
				gun.RestoreState = Json.Deserialize<PhysicalGunState>( State );
			else
				VRPlayer.Get( player )?.GiveStartingAmmo( gun );

			// Loaded by the host, which makes its magazine, then handed over
			gun.Ready = () => GiveTo( go, owner );
		}

		go.NetworkSpawn( true, null );
		Instance = go;

		if ( !go.GetComponent<PhysicalGun>().IsValid() )
			GiveTo( go, owner );
	}

	static void GiveTo( GameObject go, Connection owner )
	{
		if ( !go.IsValid() || owner is null || !go.Network.Active ) return;

		go.Network.AssignOwnership( owner );

		foreach ( var point in go.GetComponentsInChildren<AttachmentPoint>() )
		{
			if ( point.CurrentAttachable?.GameObject is { } attached && attached.IsValid() && attached.Network.Active )
				attached.Network.AssignOwnership( owner );
		}
	}

	/// <summary>
	/// Keeps what's loaded in the physical weapon and removes it. Host only.
	/// </summary>
	internal void StoreInstance()
	{
		var instance = Instance;
		Instance = null;

		if ( !instance.IsValid() ) return;

		if ( instance.GetComponent<PhysicalGun>() is { } gun )
			State = Json.Serialize( PhysicalGunState.Capture( gun ) );

		instance.Destroy();
	}
}
