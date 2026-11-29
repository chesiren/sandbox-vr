public sealed partial class VRPlayer
{
	/// <summary>
	/// The magazine, clip or round the host last handed out at the ammo pouch, filled from the reserve.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public GameObject ProvidedAmmo { get; private set; }

	/// <summary>
	/// The handed-out ammo a hand took out of the pouch: it isn't put back in by itself.
	/// </summary>
	GameObject _ammoTaken;

	/// <summary>
	/// Since we last asked the host for ammo, so a lost request is asked again but not every frame.
	/// </summary>
	TimeSince _sinceAmmoRequest = 10f;

	/// <summary>
	/// The gun the ammo pouch is for: the one in hand if only one hand holds a gun, otherwise the one out of the
	/// inventory. None while both hands hold guns, or for a weapon that isn't a gun.
	/// </summary>
	PhysicalGun ServedGun
	{
		get
		{
			var held = new[] { DominantGunplayHand, OffGunplayHand }
				.Where( x => x.IsValid() && x.IsHolding() && x.CurrentGrabbable.Interactable is PhysicalGun )
				.Select( x => (PhysicalGun)x.CurrentGrabbable.Interactable )
				.Distinct()
				.ToList();

			if ( held.Count == 1 ) return held[0];
			if ( held.Count > 1 ) return null;

			return ActiveGunInstance?.GetComponent<PhysicalGun>();
		}
	}

	BaseAmmoResource ServedType( PhysicalGun gun ) => gun.IsValid() ? VRAmmo.TypeFor( VRAmmo.CaliberOf( gun ) ) : null;

	/// <summary>
	/// Keeps one magazine, clip or round for the gun in hand waiting in the ammo pouch, and shows how many are left. One
	/// for another gun goes back into the reserve.
	/// </summary>
	void UpdateAmmoPouch()
	{
		var pouch = Holster( HolsterKind.Ammo );
		if ( !pouch.IsValid() ) return;

		var gun = ServedGun;
		var type = ServedType( gun );
		var inventory = Player.GetComponent<PlayerInventory>();
		pouch.AlwaysShown = type is not null;

		// For another gun, or none: back into the reserve
		var stored = SettleProvided( pouch, ProvidedAmmo, _ammoTaken,
			x => type is not null && VRAmmo.RoundsIn( x ) is { } inPouch && VRAmmo.TypeFor( inPouch.Caliber ) == type, out var waiting );

		var reserve = type is not null && inventory.IsValid() ? inventory.GetAmmo( type ) : 0;
		if ( !waiting && type is not null && reserve > 0 && _sinceAmmoRequest > 1f )
		{
			_sinceAmmoRequest = 0;
			HostProvideAmmo( gun.GameObject );
		}

		if ( type is null )
		{
			pouch.SetLabel( null );
			return;
		}

		var capacity = VRAmmo.CapacityOf( VRAmmo.ReloadPrefabFor( gun ) );
		var left = (stored.IsValid() ? 1 : 0) + (reserve + capacity - 1) / capacity;
		pouch.SetLabel( $"x{left}" );
	}

	/// <summary>
	/// Puts the rounds in a magazine, clip or round let go of in the ammo pouch back into the reserve.
	/// </summary>
	internal bool ReturnToReserve( BaseGunplayInteractable ammo )
	{
		if ( !ammo.IsValid() || ammo.IsProxy ) return false;

		var root = ammo.GameObject.Root;
		foreach ( var pouch in _holsters.Values )
		{
			if ( pouch.IsValid() && pouch.Stored == ammo ) pouch.Clear();
		}

		// Hidden straight away, the host removes it
		ammo.SetHolstered( true );
		ammo.FreezeMotion();
		foreach ( var renderer in root.GetComponentsInChildren<Renderer>() ) renderer.Enabled = false;

		if ( root == _ammoTaken ) _ammoTaken = null;
		if ( root == _grenadeTaken ) _grenadeTaken = null;
		HostReturnAmmo( root );
		return true;
	}

	/// <summary>
	/// Hands out one magazine, clip or round for <paramref name="gunObject"/> at the ammo pouch, filled from the reserve.
	/// </summary>
	[Rpc.Host]
	void HostProvideAmmo( GameObject gunObject )
	{
		if ( Rpc.Caller != Network.Owner || !gunObject.IsValid() ) return;
		if ( gunObject.GetComponent<PhysicalGun>() is not { } gun ) return;

		// One waiting at a time
		if ( ProvidedAmmo.IsValid() && ProvidedAmmo.GetComponent<BaseGunplayInteractable>() is { Holstered: true } ) return;

		var inventory = Player.GetComponent<PlayerInventory>();
		var type = ServedType( gun );
		var prefab = VRAmmo.ReloadPrefabFor( gun );
		if ( !inventory.IsValid() || type is null || prefab is null ) return;

		var rounds = Math.Min( VRAmmo.CapacityOf( prefab ), inventory.GetAmmo( type ) );
		if ( rounds <= 0 ) return;

		inventory.TakeAmmo( type, rounds );

		var go = prefab.Clone( PouchTransform( HolsterKind.Ammo ).WithScale( 1f ) );
		go.Tags.Add( "removable" );
		go.Tags.Add( VRDroppedAmmo.Tag );
		go.NetworkSpawn( true, null );

		ProvidedAmmo = go;
		_ = FillAndHandOver( go, rounds, Rpc.Caller );
	}

	/// <summary>
	/// Sets how many rounds handed-out ammo holds once it has counted itself, then gives it to its player.
	/// </summary>
	async Task FillAndHandOver( GameObject go, int rounds, Connection owner )
	{
		await Task.Frame();
		if ( !go.IsValid() ) return;

		go.GetComponent<RoundStore>()?.Restore( rounds );

		if ( owner is not null && go.Network.Active )
			go.Network.AssignOwnership( owner );
	}

	/// <summary>
	/// Takes the rounds in <paramref name="ammo"/> back into the reserve and removes it.
	/// </summary>
	[Rpc.Host]
	void HostReturnAmmo( GameObject ammo )
	{
		if ( Rpc.Caller != Network.Owner || !ammo.IsValid() ) return;
		if ( ammo.Network.Active && ammo.Network.Owner != Rpc.Caller ) return;

		var inventory = Player.GetComponent<PlayerInventory>();
		if ( VRAmmo.RoundsIn( ammo ) is { } inside && VRAmmo.TypeFor( inside.Caliber ) is { } type )
			inventory?.GiveAmmo( type, inside.Rounds );
		else if ( ammo.GetComponent<PhysicalGrenade>() is { PinPulled: false } )
			GiveGrenade( ammo.PrefabInstanceSource );

		if ( ammo == ProvidedAmmo ) ProvidedAmmo = null;
		if ( ammo == ProvidedGrenade ) ProvidedGrenade = null;
		ammo.Destroy();
	}

	/// <summary>
	/// Puts the rounds loaded in a gun into the reserve: a second gun of a kind already in the inventory is used up.
	/// Host only.
	/// </summary>
	void DonateRounds( GameObject weapon )
	{
		if ( weapon.GetComponent<PhysicalGun>() is not { } gun ) return;
		if ( VRAmmo.TypeFor( VRAmmo.CaliberOf( gun ) ) is not { } type ) return;

		var state = PhysicalGunState.Capture( gun );
		var rounds = state.MagazineRounds + state.InternalRounds + state.ChamberRounds;
		if ( gun.Cylinder.IsValid() ) rounds += gun.Cylinder.LiveRounds;

		if ( rounds > 0 )
			Player.GetComponent<PlayerInventory>()?.GiveAmmo( type, rounds );
	}

	/// <summary>
	/// Puts the reloads a gun comes with into the reserve, the first time it's taken out. Host only.
	/// </summary>
	internal void GiveStartingAmmo( PhysicalGun gun )
	{
		var prefab = VRAmmo.ReloadPrefabFor( gun );
		if ( VRAmmo.TypeFor( VRAmmo.CaliberOf( gun ) ) is { } type )
			Player.GetComponent<PlayerInventory>()?.GiveAmmo( type, VRAmmo.CapacityOf( prefab ) * VRAmmo.StartingReloads );
	}
}
