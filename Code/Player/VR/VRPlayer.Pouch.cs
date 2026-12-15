using Sandbox.VR;

public sealed partial class VRPlayer
{
	/// <summary>
	/// The active inventory weapon is out in the dominant hand. Otherwise it's put away in the weapon pouch on the hip,
	/// and the dominant grip takes it out from there. Physical guns are held by the gunplay hands instead.
	/// </summary>
	[Sync] public bool WeaponDrawn { get; private set; }

	/// <summary>
	/// How close the hand has to be to the weapon pouch to take the weapon out, at scale 1.
	/// </summary>
	const float PouchReach = 9f;

	readonly GripToggle _weaponGrip = new();
	BaseCombatWeapon _lastActiveWeapon;
	bool _mainGripDown;

	/// <summary>
	/// The dominant grip doesn't use or carry until it's let go: it just took the weapon out or dropped it.
	/// </summary>
	bool _mainGripSpent;

	/// <summary>
	/// The active weapon, if it's one held in the hand: not the empty hands.
	/// </summary>
	BaseCombatWeapon HoldableWeapon => ActiveWeapon is { } weapon && weapon is not (HandsWeapon or VRGunItem) ? weapon : null;

	BaseCombatWeapon ActiveWeapon => Player.GetComponent<PlayerInventory>()?.ActiveWeapon;

	/// <summary>
	/// The physical weapon that's out of the inventory, see <see cref="VRGunItem"/>.
	/// </summary>
	public GameObject ActiveGunInstance => (ActiveWeapon as VRGunItem)?.Instance;

	/// <summary>
	/// Is <paramref name="interactable"/> the physical weapon that's out of our inventory?
	/// </summary>
	public bool IsInventoryWeapon( BaseGunplayInteractable interactable ) =>
		interactable.IsValid() && ActiveGunInstance is { } instance && instance.IsValid() && interactable.GameObject.Root == instance;

	/// <summary>
	/// The weapon we let go of by holding the grip, until the host takes it out of the inventory: it isn't put back in
	/// the pouch meanwhile.
	/// </summary>
	GameObject _droppedWeapon;

	VRGunItem _lastGunItem;

	/// <summary>
	/// A weapon just switched to or given: it goes straight into the dominant hand once the host hands it over.
	/// </summary>
	VRGunItem _drawOnArrival;

	/// <summary>
	/// Puts the physical weapon that's out into the dominant hand when it was just switched to, or otherwise into its
	/// pouch once the host hands it to us, or once a hand lets go of it without putting it away.
	/// </summary>
	void UpdateGunInstance()
	{
		var item = ActiveWeapon as VRGunItem;
		if ( item != _lastGunItem )
		{
			_lastGunItem = item;
			_drawOnArrival = item;
		}

		var instance = ActiveGunInstance;
		if ( !instance.IsValid() || instance.IsProxy || instance == _droppedWeapon ) return;

		var interactable = instance.GetComponent<BaseGunplayInteractable>();
		if ( !interactable.IsValid() ) return;

		// Already in hand, like a weapon picked up off the floor
		if ( interactable.IsHeld )
		{
			_drawOnArrival = null;
			return;
		}

		// From the other hip too, when it swaps over
		if ( _drawOnArrival == item )
		{
			_drawOnArrival = null;
			if ( DominantGunplayHand is { } hand && hand.IsValid() )
			{
				hand.TakeHold( interactable );
				if ( interactable.IsHeld ) return;
			}
		}

		if ( !interactable.IsHeldByAnyone() && !VRHolster.Claims( interactable ) )
			StowGunplay( interactable );
	}

	/// <summary>
	/// A gunplay weapon was let go of by holding the grip: it leaves the inventory and stays where it falls.
	/// </summary>
	public void DropGunplay( BaseGunplayInteractable interactable )
	{
		var secondary = SecondaryGunInstance;
		if ( !IsInventoryWeapon( interactable ) && !(secondary.IsValid() && interactable.GameObject.Root == secondary) ) return;

		_droppedWeapon = interactable.GameObject.Root;
		HostDropWeapon( _droppedWeapon );
	}

	[Rpc.Host]
	void HostDropWeapon( GameObject instance )
	{
		if ( Rpc.Caller != Network.Owner || !instance.IsValid() ) return;

		var item = VRGunItem.FindFor( instance );
		if ( !item.IsValid() || item.GetComponentInParent<Player>( true ) != Player ) return;

		item.Release();
		if ( item == SecondaryItem ) SecondaryItem = null;
		Player.GetComponent<PlayerInventory>()?.Remove( item );
	}

	/// <summary>
	/// A hand took hold of a weapon lying in the world: it goes into the inventory and becomes the weapon that's out.
	/// </summary>
	public void OnGrabbedGunplay( BaseGunplayInteractable interactable )
	{
		if ( !interactable.IsValid() || !VRHolster.IsWeapon( interactable ) ) return;

		var root = interactable.GameObject.Root;
		if ( VRGunItem.FindFor( root ).IsValid() ) return;

		HostPickUpWeapon( root );
	}

	[Rpc.Host]
	void HostPickUpWeapon( GameObject weapon )
	{
		if ( Rpc.Caller != Network.Owner || !weapon.IsValid() ) return;
		if ( VRGunItem.FindFor( weapon ).IsValid() ) return;

		var source = VRGunItem.ItemPathFor( weapon.PrefabInstanceSource );
		var inventory = Player.GetComponent<PlayerInventory>();
		if ( source is null || !inventory.IsValid() ) return;

		var itemPrefab = GameObject.GetPrefab( source );

		// One of each, as with any weapon: a second one is used up
		if ( inventory.Weapons.OfType<VRGunItem>().Any( x => x.GameObject.PrefabInstanceSource == source ) )
		{
			DonateRounds( weapon );
			weapon.Destroy();
			return;
		}

		if ( !inventory.Pickup( itemPrefab, false ) ) return;

		var item = inventory.Weapons.OfType<VRGunItem>().FirstOrDefault( x => x.GameObject.PrefabInstanceSource == source );
		if ( !item.IsValid() ) return;

		item.Adopt( weapon );
		inventory.SwitchWeapon( item );
	}

	/// <summary>
	/// The active weapon is in the pouch: it doesn't fire, reload or take the second button.
	/// </summary>
	public bool WeaponStowed => HoldableWeapon.IsValid() && !WeaponDrawn;

	/// <summary>
	/// A tool was just picked: the tool gun comes out of the pouch once it's the active weapon, see <see cref="DrawToolgun"/>.
	/// </summary>
	bool _drawToolgun;

	/// <summary>
	/// Called when a tool is picked, from a menu or a dupe. Picking one means using it next, so the tool gun comes into the
	/// hand even when it was already the active weapon, put away in the pouch.
	/// </summary>
	public void DrawToolgun() => _drawToolgun = true;

	/// <summary>
	/// True for one frame when holding the grip on the drawn weapon dropped it.
	/// </summary>
	bool _dropWeapon;

	/// <summary>
	/// Takes the active weapon out of the pouch with the dominant grip, then works that grip as a toggle: a squeeze puts
	/// it back, holding the grip drops it. A newly picked weapon comes out in the hand.
	/// </summary>
	void UpdateWeaponDraw( VRController main )
	{
		var wasDown = _mainGripDown;
		_mainGripDown = Hysteresis( _mainGripDown, main.Grip.Value );
		if ( !_mainGripDown ) _mainGripSpent = false;

		// A weapon just switched to or given goes straight into the hand, see GunplayHand.CanUseHand for what was there
		var weapon = HoldableWeapon;
		if ( weapon != _lastActiveWeapon )
		{
			_lastActiveWeapon = weapon;
			WeaponDrawn = weapon.IsValid();
			_weaponGrip.Begin( _mainGripDown );
		}

		if ( !weapon.IsValid() || Player.IsSeated )
		{
			WeaponDrawn = false;
			return;
		}

		// A client only gets the tool gun once the host has switched to it, so this waits for that
		if ( _drawToolgun && weapon is Toolgun )
		{
			_drawToolgun = false;
			if ( !WeaponDrawn )
			{
				WeaponDrawn = true;
				_weaponGrip.Begin( _mainGripDown );
			}
		}

		if ( WeaponDrawn )
		{
			switch ( _weaponGrip.Update( _mainGripDown ) )
			{
				case GripToggle.Outcome.Stow:
					WeaponDrawn = false;
					VRMode.Pulse( main, 0.3f, 0.05f );
					break;

				case GripToggle.Outcome.Drop:
					WeaponDrawn = false;
					_dropWeapon = true;
					_mainGripSpent = true;
					VRMode.Pulse( main, 0.6f, 0.3f );
					break;
			}

			return;
		}

		// A gunplay object in or at the hand takes the squeeze first
		var hand = DominantGunplayHand;
		if ( hand.IsValid() && (hand.IsHolding() || hand.Target.IsValid()) ) return;

		if ( _mainGripDown && !wasDown && DominantHand.Position.Distance( WeaponPouch.Position ) < PouchReach * BodyScale )
		{
			WeaponDrawn = true;
			_weaponGrip.Begin( true );
			_mainGripSpent = true;
			VRMode.Pulse( main, 0.3f, 0.3f );
		}
	}

	/// <summary>
	/// Where the active weapon's world model goes: in the hand when it's drawn, in the weapon pouch otherwise.
	/// </summary>
	Transform HeldWeaponTransform => WeaponDrawn || !HoldableWeapon.IsValid()
		? new Transform( DominantHand.Position, Aim.Rotation )
		: WeaponPouch;
}
