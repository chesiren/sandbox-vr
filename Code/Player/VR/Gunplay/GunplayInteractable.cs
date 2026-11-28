/// <summary>
/// A whole object VR hands hold and move about: a gun, a magazine, a round. The holder's machine pulls its body to the
/// hand every physics step; a second hand on a grab point tagged secondary aims it along both hands, and carries it on
/// alone if the first hand lets go. Ported from gunbuilder.
/// </summary>
public class GunplayInteractable : BaseGunplayInteractable
{
	/// <summary>
	/// The second hand's grab point, while both hands hold this.
	/// </summary>
	public IGrabbable SecondaryGrabPoint => heldGrabbables.FirstOrDefault( x => x.Tags.Has( "secondary" ) );

	/// <summary>
	/// The grab point whose hand moves this: the primary while it's held, otherwise a held secondary one, like a front
	/// grip still held after the hand on the main grip let go.
	/// </summary>
	public IGrabbable CarryingGrabPoint => PrimaryGrabPoint is { IsHeld: true } primary ? primary : SecondaryGrabPoint is { IsHeld: true } secondary ? secondary : null;

	/// <summary>
	/// How this is turned relative to the hand holding it by a secondary grab point alone.
	/// </summary>
	Rotation _supportHold = Rotation.Identity;

	/// <summary>
	/// Higher is heavier: it takes longer to follow the hand.
	/// </summary>
	[Property] public float MassScale { get; set; } = 1.0f;

	/// <summary>
	/// How much faster than the hand it flies when let go of mid-swing: above 1 for something light to throw, like a
	/// grenade.
	/// </summary>
	[Property] public float ThrowScale { get; set; } = 1.0f;

	/// <summary>
	/// Can <paramref name="attachable"/> go into one of our attachment points?
	/// </summary>
	public virtual bool CanAccept( Attachable attachable ) => true;

	protected override bool CanInteract( IGrabbable grabbable, GunplayHand hand )
	{
		// What's in a gun comes out with its button, not by pulling at it
		if ( GetComponent<Attachable>() is { IsAttached: true } ) return false;

		return base.CanInteract( grabbable, hand );
	}

	/// <summary>
	/// Puts <paramref name="attachable"/> into <paramref name="attachmentPoint"/>, like a magazine into this gun.
	/// </summary>
	public void Attach( Attachable attachable, AttachmentPoint attachmentPoint, bool playSound = true )
	{
		attachable.OnAttach( attachmentPoint, playSound );
		OnAttachableAdded( attachable, attachmentPoint );
	}

	/// <summary>
	/// Takes <paramref name="attachable"/> out of <paramref name="attachmentPoint"/>.
	/// </summary>
	public void Detach( Attachable attachable, AttachmentPoint attachmentPoint )
	{
		attachable.OnDetach( attachmentPoint );
		OnAttachableRemoved( attachable, attachmentPoint );
	}

	/// <summary>
	/// Something came out of one of our attachment points.
	/// </summary>
	protected virtual void OnAttachableRemoved( Attachable attachable, AttachmentPoint attachmentPoint ) { }

	/// <summary>
	/// Something went into one of our attachment points.
	/// </summary>
	protected virtual void OnAttachableAdded( Attachable attachable, AttachmentPoint attachmentPoint ) { }

	protected override void OnInteract( IGrabbable grabbable, GunplayHand hand )
	{
		base.OnInteract( grabbable, hand );

		// Picked up by a secondary grab point alone: hold it turned the way the grab point is, as the primary does
		if ( grabbable.Tags.Has( "secondary" ) && PrimaryGrabPoint is not { IsHeld: true } )
			_supportHold = (WorldRotation.Inverse * grabbable.GameObject.WorldRotation).Inverse;

		// Keyframed while held: the hand moves it by its velocity
		FreezeMotion();
	}

	protected override void OnStopInteract( IGrabbable grabbable, GunplayHand hand )
	{
		base.OnStopInteract( grabbable, hand );

		// The main hand let go but the other still holds on: it carries this on, turned just as it is now
		if ( grabbable == PrimaryGrabPoint && SecondaryGrabPoint?.Hand is { } support && support.IsValid() )
			_supportHold = support.HoldRotation.Inverse * WorldRotation;

		// Let go of because someone else took it: they move it now
		if ( heldGrabbables.Count > 0 || !Rigidbody.IsValid() || IsProxy ) return;

		// Something attached to a gun stays put; otherwise it falls, with the hand's swing as a throw
		if ( GetComponent<Attachable>() is { IsAttached: true } ) return;

		FreezeMotion( false );

		if ( hand.IsValid() )
			Rigidbody.Velocity = hand.ThrowVelocity * ThrowScale;
	}

	/// <summary>
	/// The rotation to hold this at.
	/// </summary>
	protected virtual Rotation GetHoldRotation()
	{
		var primary = PrimaryGrabPoint;
		if ( primary is not { IsHeld: true } )
			return CarryingGrabPoint?.Hand is { } support ? support.HoldRotation * _supportHold : WorldRotation;

		var targetRotation = primary.Hand.HoldRotation;

		// Held by both hands, swing it so its grab points line up with the hands. The roll stays the first hand's: taking
		// it from the second hand, as gunbuilder did, rolls the gun over unless that hand holds a vertical grip
		if ( SecondaryGrabPoint is { } secondary && secondary.Hand.IsValid() )
		{
			var between = WorldRotation.Inverse * (secondary.GameObject.WorldPosition - primary.GameObject.WorldPosition);
			var from = (targetRotation * between).Normal;
			var to = (secondary.Hand.WorldPosition - primary.Hand.WorldPosition).Normal;

			if ( !from.IsNearZeroLength && !to.IsNearZeroLength )
				targetRotation = Rotation.FromToRotation( from, to ) * targetRotation;
		}

		return targetRotation;
	}

	/// <summary>
	/// Shifts where this is held, in world space, like a gun's kick back along its barrel.
	/// </summary>
	protected virtual Vector3 GetHoldOffset() => Vector3.Zero;

	/// <summary>
	/// Pulls the rigidbody towards the holding hand, its grab point onto the hand, slower the heavier it is.
	/// </summary>
	protected void PositionInteractable()
	{
		var carrying = CarryingGrabPoint;
		if ( carrying?.Hand is not { } hand || !Rigidbody.IsValid() ) return;

		// Bring the grab point, not the middle of the body, onto the hand
		var holdPos = hand.HoldPosition;
		var target = holdPos - (carrying.GameObject.WorldPosition - Rigidbody.WorldPosition) + GetHoldOffset();

		var velocity = Rigidbody.Velocity;
		Vector3.SmoothDamp( Rigidbody.WorldPosition, target, ref velocity, 0.2f * MassScale, Time.Delta );
		Rigidbody.Velocity = velocity;

		var angularVelocity = Rigidbody.AngularVelocity;
		Rotation.SmoothDamp( Rigidbody.WorldRotation, GetHoldRotation(), ref angularVelocity, 0.15f * MassScale, Time.Delta );
		Rigidbody.AngularVelocity = angularVelocity;
	}

	protected override void OnHolderLost()
	{
		// Keyframed in a hand that's gone: let it fall
		if ( GetComponent<Attachable>() is not { IsAttached: true } )
			FreezeMotion( false );
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();

		if ( IsProxy ) return;

		if ( IsHeld && CarryingGrabPoint is not null )
			PositionInteractable();
	}

	/// <summary>
	/// Makes every hand holding this let go.
	/// </summary>
	public void ClearAllInteractions()
	{
		foreach ( var point in heldGrabbables.ToList() )
		{
			if ( point is GrabPoint grabPoint ) grabPoint.StopGrabbing( point.Hand, true );
			else StopInteract( point, true );
		}
	}
}
