using System.Collections.Immutable;

/// <summary>
/// Something VR hands hold by its <see cref="GrabPoint"/>s: a gun, a magazine, a round, or a moving part of a gun like
/// its slide. Ported from gunbuilder.
/// <para>Over the network the hand that takes hold of it takes ownership of the object, then moves it and keeps its
/// state, and everyone else follows. What another player holds can't be taken out of their hand. Only VR hands hold these: the carry (use) never picks them up, so a desktop player
/// can't take or equip one.</para>
/// </summary>
public class BaseGunplayInteractable : Component, ICarryEvent, IPhysgunEvent, IToolgunEvent
{
	[Property] public Rigidbody Rigidbody { get; set; }

	/// <summary>
	/// Since we last started or stopped interacting with this.
	/// </summary>
	protected TimeSince TimeSinceInteract { get; set; } = 1;

	/// <summary>
	/// The grab points of this interactable being held right now, on the holder's machine.
	/// </summary>
	protected HashSet<IGrabbable> heldGrabbables = new();

	public virtual IEnumerable<IGrabbable> GrabbableDirectory => GetComponentsInChildren<GrabPoint>( false, true );

	public virtual ImmutableHashSet<IGrabbable> HeldGrabPoints => ImmutableHashSet.CreateRange( heldGrabbables );

	/// <summary>
	/// Is a hand holding this, on this machine?
	/// </summary>
	public virtual bool IsHeld => heldGrabbables.Any( x => x.IsHeld );

	/// <summary>
	/// A hand holds this on its owner's machine. Synced, so nobody else takes it out of that hand.
	/// </summary>
	[Sync] public bool HeldByOwner { get; private set; }

	/// <summary>
	/// Kept in a <see cref="VRHolster"/> on its owner's hip. Synced, so nobody else takes it from there.
	/// </summary>
	[Sync] public bool Holstered { get; private set; }

	/// <summary>
	/// Is a hand holding this, or any other part of the same object, like the gun a slide's on? Or is it in a holster?
	/// On every machine.
	/// </summary>
	public bool IsHeldByAnyone()
	{
		var root = GameObject.Network.RootGameObject ?? GameObject.Root;
		return root.IsValid() && root.GetComponentsInChildren<BaseGunplayInteractable>().Any( x => x.HeldByOwner || x.Holstered );
	}

	/// <summary>
	/// Marks this as kept in a holster or not, on its owner's machine. A holstered object moves through everything
	/// but the hands, so it doesn't shove props about at the hip.
	/// </summary>
	public void SetHolstered( bool holstered )
	{
		if ( IsProxy ) return;

		Holstered = holstered;
		Tags.Set( "holstered", holstered );
	}

	/// <summary>
	/// Is another player's hand holding this, or any other part of the same object?
	/// </summary>
	public bool IsHeldByOther() => IsProxy && IsHeldByAnyone();

	/// <summary>
	/// The grab point that isn't tagged secondary.
	/// </summary>
	public virtual IGrabbable PrimaryGrabPoint => GrabbableDirectory.FirstOrDefault( x => !x.Tags.Has( "secondary" ) );

	/// <summary>
	/// A delay between starting and stopping an interaction.
	/// </summary>
	protected const float InteractDelay = 0.4f;

	protected override void OnStart()
	{
		// Whoever's hand takes hold of it takes it over, and it stays in the game when they leave
		if ( Networking.IsHost && GameObject.Network.Active && GameObject.Network.RootGameObject == GameObject )
		{
			GameObject.Network.SetOwnerTransfer( OwnerTransfer.Takeover );
			GameObject.Network.SetOrphanedMode( NetworkOrphaned.Host );
		}
	}

	/// <summary>
	/// Turns every grab point on or off, so hands can or can't take hold of this.
	/// </summary>
	public void SetGrabPointsEnabled( bool enabled )
	{
		foreach ( var grabPoint in GrabbableDirectory )
			grabPoint.GameObject.Enabled = enabled;
	}

	/// <summary>
	/// Can <paramref name="hand"/> take hold of this by <paramref name="grabbable"/>? Not straight after letting go, nor while someone else holds it.
	/// </summary>
	protected virtual bool CanInteract( IGrabbable grabbable, GunplayHand hand )
	{
		if ( grabbable is null ) return false;
		if ( TimeSinceInteract < InteractDelay ) return false;
		if ( grabbable.IsHeld ) return false;
		if ( hand.IsHolding() ) return false;
		if ( IsHeldByOther() ) return false;

		return grabbable.CanStartGrabbing( this, hand );
	}

	/// <summary>
	/// Can <paramref name="hand"/> let go of <paramref name="grabbable"/>? Not straight after taking hold.
	/// </summary>
	protected virtual bool CanStopInteract( IGrabbable grabbable, GunplayHand hand )
	{
		if ( TimeSinceInteract < InteractDelay ) return false;
		return grabbable.CanStopGrabbing( this, hand );
	}

	/// <summary>
	/// A hand takes hold of one of our grab points.
	/// </summary>
	public bool Interact( GunplayHand hand, IGrabbable grabbable = null )
	{
		grabbable ??= GrabbableDirectory.FirstOrDefault();

		if ( !CanInteract( grabbable, hand ) ) return false;

		TakeOwnership();

		if ( hand.IsValid() )
			hand.CurrentGrabbable = grabbable;

		heldGrabbables.Add( grabbable );
		UpdateHeldByOwner();
		OnInteract( grabbable, hand );

		return true;
	}

	/// <summary>
	/// A hand lets go of one of our grab points. <paramref name="force"/> skips the delay.
	/// </summary>
	public bool StopInteract( IGrabbable grabbable, bool force = false )
	{
		var hand = grabbable.Hand;

		if ( !force && !CanStopInteract( grabbable, hand ) ) return false;

		if ( hand.IsValid() )
			hand.CurrentGrabbable = null;

		heldGrabbables.Remove( grabbable );
		UpdateHeldByOwner();
		OnStopInteract( grabbable, hand );

		return true;
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy )
		{
			Tags.Set( "holstered", Holstered );
			return;
		}

		// Still marked holstered, but no holster here keeps it: its owner died, left, or took the headset off
		if ( Holstered && !IsHeld && !VRHolster.Claims( this ) )
		{
			SetHolstered( false );
			FreezeMotion( false );
		}

		// Ours now and still marked held, but by nobody here: whoever held it left, or something else took it from them
		if ( HeldByOwner && !IsHeld )
		{
			HeldByOwner = false;
			OnHolderLost();
		}
	}

	void UpdateHeldByOwner()
	{
		if ( !IsProxy ) HeldByOwner = IsHeld;
	}

	/// <summary>
	/// We took this over from a holder who never let go of it, like a player who left with it in their hand.
	/// </summary>
	protected virtual void OnHolderLost() { }

	/// <summary>
	/// A hand let go of one of its grab points.
	/// </summary>
	protected virtual void OnStopInteract( IGrabbable grabbable, GunplayHand hand )
	{
		TimeSinceInteract = 0;
	}

	/// <summary>
	/// A hand took hold of one of its grab points.
	/// </summary>
	protected virtual void OnInteract( IGrabbable grabbable, GunplayHand hand )
	{
		TimeSinceInteract = 0;
	}

	/// <summary>
	/// Makes this machine the owner of the object, and of what's attached to it, so it can move them and change their
	/// state.
	/// </summary>
	public void TakeOwnership()
	{
		var root = GameObject.Network.RootGameObject;
		if ( !root.IsValid() || !root.Network.Active ) return;

		if ( root.IsProxy )
			root.Network.TakeOwnership();

		// The magazine in a gun feeds it: racking the slide of a gun someone else put down takes theirs as well
		foreach ( var point in root.GetComponentsInChildren<AttachmentPoint>() )
			point.CurrentAttachable?.Interactable?.TakeOwnership();
	}

	/// <summary>
	/// Stops the rigidbody's physics, or lets it move again with <c>false</c>.
	/// </summary>
	public void FreezeMotion( bool frozen = true )
	{
		if ( Rigidbody.IsValid() )
			Rigidbody.MotionEnabled = !frozen;
	}

	// The hands hold these, never the carry: a desktop player can't pick one up, and a VR player's grip goes to the hand
	void ICarryEvent.OnCarryGrab( PlayerCarryEvent e ) => e.Cancelled = true;

	// Not out of a hand, nor out of a gun: the physgun freezing or moving it fought the hand or the gun holding it
	void IPhysgunEvent.OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		if ( IsHeldByAnyone() || GetComponent<Attachable>() is { IsAttached: true } )
			e.Cancelled = true;
	}

	// Nobody welds or removes what a VR player's holding
	void IToolgunEvent.OnToolgunSelect( IToolgunEvent.SelectEvent e )
	{
		if ( IsHeldByAnyone() )
			e.Cancelled = true;
	}
}
