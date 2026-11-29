public sealed partial class VRPlayer
{
	/// <summary>
	/// The physical weapon on the other hip: the one that was out before the weapon now out of the inventory. Its
	/// physical weapon stays out, so a gun can be held in each hand. Picking it again swaps the two.
	/// </summary>
	[Sync( SyncFlags.FromHost )] public VRGunItem SecondaryItem { get; private set; }

	/// <summary>
	/// The weapon that was on the other hip, put away once the switch is over unless it's the one now out.
	/// </summary>
	VRGunItem _leavingSecondary;

	/// <summary>
	/// The physical weapon on the other hip, see <see cref="SecondaryItem"/>.
	/// </summary>
	public GameObject SecondaryGunInstance => SecondaryItem.IsValid() ? SecondaryItem.Instance : null;

	/// <summary>
	/// The weapon that was out is being put away with its physical weapon still out: it goes to the other hip, and the
	/// one there goes away. Host only.
	/// </summary>
	internal void HostOnGunHolstered( VRGunItem item )
	{
		var previous = SecondaryItem;
		SecondaryItem = item;

		if ( !previous.IsValid() || previous == item ) return;

		_leavingSecondary = previous;
		_ = PutAwayLeavingSecondary();
	}

	/// <summary>
	/// A weapon became the one out. If it was on the other hip it keeps its physical weapon. Host only.
	/// </summary>
	internal void HostOnGunEquipped( VRGunItem item )
	{
		if ( item == _leavingSecondary ) _leavingSecondary = null;
		if ( item == SecondaryItem ) SecondaryItem = null;
	}

	async Task PutAwayLeavingSecondary()
	{
		// The weapon switch to it, if that's what this is, comes in the same frame
		await Task.Frame();

		var leaving = _leavingSecondary;
		_leavingSecondary = null;

		if ( leaving.IsValid() && leaving != SecondaryItem && !leaving.IsActive )
			leaving.StoreInstance();
	}

	/// <summary>
	/// Puts the second weapon in its pouch once the host hands it to us, or once a hand lets go of it without putting
	/// it away.
	/// </summary>
	void UpdateSecondaryInstance()
	{
		var instance = SecondaryGunInstance;
		if ( !instance.IsValid() || instance.IsProxy || instance == _droppedWeapon ) return;

		var interactable = instance.GetComponent<BaseGunplayInteractable>();
		if ( !interactable.IsValid() || interactable.IsHeldByAnyone() || VRHolster.Claims( interactable ) ) return;

		Holster( HolsterKind.Secondary )?.TryStore( interactable );
	}
}
