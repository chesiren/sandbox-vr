public sealed partial class VRPlayer
{
	/// <summary>
	/// A kind of physical grenade: how many are left is kept in the inventory's reserve under its ammo type.
	/// </summary>
	record GrenadeType( string AmmoPath, string PrefabPath )
	{
		public BaseAmmoResource Ammo => ResourceLibrary.Get<BaseAmmoResource>( AmmoPath );
	}

	static readonly GrenadeType[] GrenadeTypes =
	{
		new( "ammo/grenade.ammo", "weapons/vr/grenade/grenade_vr.prefab" ),
	};

	/// <summary>
	/// The kind of grenade the grenade pouch hands out, see <see cref="GrenadeTypes"/>.
	/// </summary>
	[Sync] public int SelectedGrenade { get; private set; }

	/// <summary>
	/// The grenade the host last handed out at the grenade pouch, taken from the reserve.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public GameObject ProvidedGrenade { get; private set; }

	GameObject _grenadeTaken;
	TimeSince _sinceGrenadeRequest = 10f;

	/// <summary>
	/// The kind of grenade a physical grenade prefab is, or -1.
	/// </summary>
	static int GrenadeTypeOf( string prefabPath ) =>
		string.IsNullOrEmpty( prefabPath ) ? -1 : Array.FindIndex( GrenadeTypes, x => string.Equals( x.PrefabPath, prefabPath.TrimStart( '/' ), StringComparison.OrdinalIgnoreCase ) );

	/// <summary>
	/// Gives a VR player one more grenade of the kind <paramref name="prefabPath"/> is, rather than spawning it in the
	/// world. False if it isn't a grenade. Host only.
	/// </summary>
	public bool GiveGrenade( string prefabPath )
	{
		var type = GrenadeTypeOf( prefabPath );
		if ( type < 0 || GrenadeTypes[type].Ammo is not { } ammo ) return false;

		Player.GetComponent<PlayerInventory>()?.GiveAmmo( ammo, 1 );
		return true;
	}

	int GrenadesLeft( int type ) =>
		Player.GetComponent<PlayerInventory>() is { } inventory && GrenadeTypes[type].Ammo is { } ammo ? inventory.GetAmmo( ammo ) : 0;

	/// <summary>
	/// Keeps one grenade of the chosen kind waiting in the grenade pouch while there are any left, and shows how many.
	/// </summary>
	void UpdateGrenadePouch()
	{
		var pouch = Holster( HolsterKind.Grenade );
		if ( !pouch.IsValid() ) return;

		// None of the chosen kind left: the next kind that has some
		if ( GrenadesLeft( SelectedGrenade ) == 0 && !pouch.Stored.IsValid() )
			SelectNextGrenade( false );

		var stored = SettleProvided( pouch, ProvidedGrenade, _grenadeTaken, x => GrenadeTypeOf( x.PrefabInstanceSource ) == SelectedGrenade, out var waiting );

		var left = GrenadesLeft( SelectedGrenade );
		if ( !waiting && left > 0 && _sinceGrenadeRequest > 1f )
		{
			_sinceGrenadeRequest = 0;
			HostProvideGrenade( SelectedGrenade );
		}

		var total = left + (stored.IsValid() ? 1 : 0);
		pouch.AlwaysShown = total > 0;
		pouch.SetLabel( total > 0 ? $"x{total}" : null );
	}

	/// <summary>
	/// Moves on to the next kind of grenade that has some left. The one waiting in the pouch goes back when
	/// <paramref name="returnWaiting"/>.
	/// </summary>
	void SelectNextGrenade( bool returnWaiting )
	{
		for ( var i = 1; i < GrenadeTypes.Length; i++ )
		{
			var next = (SelectedGrenade + i) % GrenadeTypes.Length;
			if ( GrenadesLeft( next ) == 0 ) continue;

			SelectedGrenade = next;
			if ( returnWaiting && Holster( HolsterKind.Grenade )?.Stored is { } waiting && waiting.IsValid() )
				ReturnToReserve( waiting );
			return;
		}
	}

	bool _mainStickWasDown;
	bool _offStickWasDown;

	/// <summary>
	/// Clicking a stick with that hand empty in the grenade pouch picks the next kind of grenade. Says which sticks are
	/// taken by it, so they don't open the weapon wheel or run.
	/// </summary>
	(bool Main, bool Off) UpdateGrenadeChoice( bool mainStick, bool offStick )
	{
		var mainAt = HandAtPouch( DominantGunplayHand, HolsterKind.Grenade );
		var offAt = HandAtPouch( OffGunplayHand, HolsterKind.Grenade );

		if ( (mainAt && mainStick && !_mainStickWasDown) || (offAt && offStick && !_offStickWasDown) )
			SelectNextGrenade( true );

		_mainStickWasDown = mainStick;
		_offStickWasDown = offStick;
		return (mainAt, offAt);
	}

	/// <summary>
	/// The hand is empty and in the pouch of this kind.
	/// </summary>
	bool HandAtPouch( GunplayHand hand, HolsterKind kind ) =>
		hand.IsValid() && !hand.IsHolding() && Holster( kind ) is { } pouch && hand.WorldPosition.Distance( pouch.WorldPosition ) <= pouch.Radius;

	/// <summary>
	/// Hands out one grenade of the kind <paramref name="type"/> at the grenade pouch, from the reserve.
	/// </summary>
	[Rpc.Host]
	void HostProvideGrenade( int type )
	{
		if ( Rpc.Caller != Network.Owner || type < 0 || type >= GrenadeTypes.Length ) return;

		// One waiting at a time
		if ( ProvidedGrenade.IsValid() && ProvidedGrenade.GetComponent<BaseGunplayInteractable>() is { Holstered: true } ) return;

		var inventory = Player.GetComponent<PlayerInventory>();
		var grenade = GrenadeTypes[type];
		if ( !inventory.IsValid() || grenade.Ammo is not { } ammo || inventory.GetAmmo( ammo ) <= 0 ) return;
		if ( GameObject.GetPrefab( grenade.PrefabPath ) is not { } prefab ) return;

		inventory.TakeAmmo( ammo, 1 );

		var go = prefab.Clone( PouchTransform( HolsterKind.Grenade ).WithScale( 1f ) );
		go.Tags.Add( "removable" );
		go.Tags.Add( VRDroppedAmmo.Tag );
		go.NetworkSpawn( true, null );

		ProvidedGrenade = go;
		_ = FillAndHandOver( go, 0, Rpc.Caller );
	}

	/// <summary>
	/// Takes in what the host handed out at <paramref name="pouch"/> once it's ours, and hands back what's in it if it
	/// no longer <paramref name="matches"/>. What's in the pouch after that, and whether one's on its way.
	/// </summary>
	BaseGunplayInteractable SettleProvided( VRHolster pouch, GameObject provided, GameObject taken, Func<GameObject, bool> matches, out bool waiting )
	{
		waiting = provided.IsValid() && provided != taken;
		var stored = pouch.Stored;

		if ( waiting && !provided.IsProxy && !stored.IsValid() && provided.GetComponent<BaseGunplayInteractable>() is { } interactable && !interactable.IsHeld )
		{
			pouch.TryStore( interactable );
			stored = pouch.Stored;
		}

		if ( stored.IsValid() && !matches( stored.GameObject.Root ) )
		{
			ReturnToReserve( stored );
			waiting = false;
			return null;
		}

		return stored;
	}
}
