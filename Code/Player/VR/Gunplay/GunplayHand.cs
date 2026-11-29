using Sandbox.VR;

/// <summary>
/// One of the local VR player's hands, for taking hold of gunplay objects: the physical guns, their magazines and
/// rounds. It follows its controller and grabs the <see cref="IGrabbable"/> it's touching, or pointing at close by,
/// when the grab point's input is down. Ported from gunbuilder's Hand.
/// <para>Only on the VR player's own machine, made by <see cref="VRPlayer"/>, and not networked: what it holds is,
/// through the held object's ownership.</para>
/// </summary>
public sealed class GunplayHand : Component, Component.ITriggerListener
{
	/// <summary>
	/// How far in front of the hand a grab point can be pointed at and taken.
	/// </summary>
	const float PointReach = 96f;

	/// <summary>
	/// How far down an input has to be to count.
	/// </summary>
	const float Deadzone = 0.25f;

	/// <summary>
	/// The hand pose from the controller's grip: gunbuilder's hand model sat back a little and pitched 45 degrees down
	/// from it, and its guns are set up to be held that way.
	/// </summary>
	static readonly Rotation HoldOffset = new( 0f, 0.3826835f, 0f, 0.9238795f );

	public bool IsLeft { get; set; }

	public VRPlayer Owner { get; set; }

	public VRController Controller => IsLeft ? Input.VR?.LeftHand : Input.VR?.RightHand;

	/// <summary>
	/// What this hand holds right now.
	/// </summary>
	public IGrabbable CurrentGrabbable { get; set; }

	/// <summary>
	/// What this hand would take hold of now, as of its last update. While there's one, the grip goes to it rather than
	/// to using and carrying.
	/// </summary>
	public IGrabbable Target { get; private set; }

	/// <summary>
	/// How far the hand moved last frame.
	/// </summary>
	public Vector3 Velocity { get; private set; }

	/// <summary>
	/// How fast something let go of by this hand flies.
	/// </summary>
	public Vector3 ThrowVelocity => Owner.IsValid() ? Owner.HandThrowVelocity( IsLeft ) : Velocity / MathF.Max( Time.Delta, 0.001f );

	/// <summary>
	/// Where what it holds goes.
	/// </summary>
	public Vector3 HoldPosition => WorldPosition;

	/// <summary>
	/// How what it holds is turned.
	/// </summary>
	public Rotation HoldRotation => WorldRotation * HoldOffset;

	/// <summary>
	/// How the fingers sit around what it holds, if that says.
	/// </summary>
	public HandPreset ActivePreset => (CurrentGrabbable as GrabPoint)?.Preset;

	readonly HashSet<IGrabbable> _hovered = new();

	readonly GripToggle _toggle = new();

	/// <summary>
	/// Holds a weapon by its grip in toggle mode, see <see cref="GripToggle"/>: it stays held with the grip let go.
	/// </summary>
	bool _latched;

	/// <summary>
	/// The grip doesn't count until it's let go, after it dropped a weapon: still down, it took the weapon straight back.
	/// </summary>
	bool _gripBlocked;

	/// <summary>
	/// Holds a weapon by its grip in toggle mode: a squeeze puts it away, holding the grip drops it.
	/// </summary>
	public bool IsLatched => _latched && CurrentGrabbable.IsValid();

	/// <summary>
	/// How far through holding the grip down to drop the weapon it holds, from 0 to 1.
	/// </summary>
	public float DropProgress => IsLatched ? _toggle.DropProgress : 0f;

	public bool IsHolding() => CurrentGrabbable.IsValid();

	public bool IsGripDown() => !_gripBlocked && Controller is { } c && c.Grip.Value > Deadzone;

	/// <summary>
	/// The main grip of a weapon is held in toggle mode. Magazines, rounds, slides, front grips and grenades (thrown by
	/// letting go) are held as long as their input's down.
	/// </summary>
	static bool IsToggleGrip( IGrabbable grabbable ) =>
		grabbable is GrabPoint point && point.GrabInput == GrabInputType.Grip && point.Interactable is { } interactable
		&& interactable.PrimaryGrabPoint == grabbable && VRHolster.IsWeapon( interactable );

	public bool IsTriggerDown() => Controller is { } c && c.Trigger.Value > Deadzone;

	public bool IsDown( GrabInputType inputType ) => inputType switch
	{
		GrabInputType.Hover => true,
		GrabInputType.Grip => IsGripDown(),
		GrabInputType.Trigger => IsTriggerDown(),
		_ => false
	};

	void StartGrabbing( IGrabbable grabbable )
	{
		if ( CurrentGrabbable == grabbable ) return;
		if ( !IsDown( grabbable.GrabInput ) ) return;

		Grab( grabbable );
	}

	/// <summary>
	/// Puts the weapon taken out of the inventory straight into this hand, held by its grip as if it had been grabbed:
	/// what the hand held goes back in its pouch first.
	/// </summary>
	public void TakeHold( BaseGunplayInteractable interactable )
	{
		if ( !interactable.IsValid() || interactable.PrimaryGrabPoint is not { } grip || !CanUseHand() ) return;

		if ( IsLatched ) Stow();
		else StopGrabbing( true );

		// Lined up with the hand already, rather than flying up from the hip
		interactable.WorldRotation = HoldRotation;
		interactable.WorldPosition = HoldPosition - (grip.GameObject.WorldPosition - interactable.WorldPosition);

		Grab( grip );
	}

	void Grab( IGrabbable grabbable )
	{
		if ( grabbable.StartGrabbing( this ) )
		{
			CurrentGrabbable = grabbable;
			VRMode.Pulse( Controller, 0.3f, 0.3f );

			_latched = IsToggleGrip( grabbable );
			if ( _latched ) _toggle.Begin( IsGripDown() );

			Owner?.OnGrabbedGunplay( grabbable.Interactable );
		}
	}

	/// <summary>
	/// Lets go of the weapon held in toggle mode and puts it back in its pouch.
	/// </summary>
	void Stow()
	{
		var interactable = CurrentGrabbable?.Interactable;
		StopGrabbing( true );

		if ( interactable.IsValid() && Owner.IsValid() )
			Owner.StowGunplay( interactable );
	}

	/// <summary>
	/// Lets go of the weapon held in toggle mode, into the world, with the hand's swing.
	/// </summary>
	void Drop()
	{
		var interactable = CurrentGrabbable?.Interactable;
		if ( interactable.IsValid() && Owner.IsValid() )
			Owner.DropGunplay( interactable );

		StopGrabbing( true );
		_gripBlocked = true;
		VRMode.Pulse( Controller, 0.6f, 0.3f );
	}

	/// <summary>
	/// Lets go of what it holds. <paramref name="force"/> doesn't wait for the delay after grabbing.
	/// </summary>
	public void StopGrabbing( bool force = false )
	{
		var current = CurrentGrabbable;
		if ( current is null ) return;

		var released = current is GrabPoint grabPoint && grabPoint.IsValid() ? grabPoint.StopGrabbing( this, force ) : current.IsValid() && current.StopGrabbing( this );

		if ( released || !current.IsValid() )
		{
			_hovered.Remove( current );
			CurrentGrabbable = null;
			_latched = false;
		}
	}

	void UpdateTrackedLocation()
	{
		if ( Controller is not { } controller ) return;

		var grip = controller.Transform;
		var previous = WorldPosition;

		WorldTransform = new Transform( grip.Position + grip.Rotation.Forward * -2f, grip.Rotation );
		Velocity = WorldPosition - previous;
	}

	/// <summary>
	/// A grabbable the hand points at, close by.
	/// </summary>
	IGrabbable LookForHandAligned( float size )
	{
		var forward = HoldRotation.Forward;

		var tr = Scene.Trace.Ray( WorldPosition, WorldPosition + forward * PointReach )
			.IgnoreGameObjectHierarchy( GameObject )
			.IgnoreGameObjectHierarchy( Owner?.GameObject )
			.Size( size )
			.Run();

		if ( !tr.Hit || !tr.GameObject.IsValid() ) return null;

		// Any of its grab points, the gun's grips as well as its slide's: the nearest one the input that's down takes
		var candidates = tr.GameObject.Root.GetComponentsInChildren<GrabPoint>().Cast<IGrabbable>();
		return Best( candidates, tr.HitPosition );
	}

	bool CanTake( IGrabbable grabbable ) => grabbable.IsValid() && !grabbable.IsHeld && grabbable.GameObject.Active && !IsUnheldSupport( grabbable )
		&& (grabbable is not GrabPoint point || point.Fits( this ))
		&& !(grabbable.Interactable?.IsHeldByOther() ?? false);

	/// <summary>
	/// A support grip, like the SG-5's front one, on a gun nobody holds by its grip yet. Unless it can hold the gun alone,
	/// it isn't taken: it was nearer the hand than the grip and got in the way of picking the gun up.
	/// </summary>
	static bool IsUnheldSupport( IGrabbable grabbable ) =>
		grabbable is GrabPoint { IsSecondaryGrabPoint: true, CanHoldAlone: false } support && support.PrimaryGrabPoint is not IGrabbable { IsHeld: true };

	/// <summary>
	/// Of grab points close together, the one taken with an input that's down comes first, then the nearest: the SG-5's
	/// front grip (grip) sits right by its cocking handle (trigger), and squeezing the grip should take the grip.
	/// </summary>
	IGrabbable Best( IEnumerable<IGrabbable> candidates, Vector3 near ) => candidates
		.Where( CanTake )
		.OrderBy( x => x.GrabInput == GrabInputType.Hover || IsDown( x.GrabInput ) ? 0 : 1 )
		.ThenBy( x => x.GameObject.WorldPosition.Distance( near ) )
		.FirstOrDefault();

	IGrabbable TryFindGrabbable()
	{
		if ( CurrentGrabbable.IsValid() ) return CurrentGrabbable;

		_hovered.RemoveWhere( x => !x.IsValid() );

		var touching = Best( _hovered, WorldPosition );
		if ( touching.IsValid() ) return touching;

		return LookForHandAligned( 1f ) ?? LookForHandAligned( 5f );
	}

	/// <summary>
	/// The hand can't hold anything while the player's seated, carrying something, or in a menu. Nor while it holds
	/// the inventory weapon, see <see cref="VRPlayer.WeaponDrawn"/>.
	/// </summary>
	bool CanUseHand()
	{
		if ( !Owner.IsValid() || !Owner.IsLocalVR ) return false;

		var player = Owner.Player;
		if ( !player.IsValid() || player.IsSeated ) return false;
		if ( player.GetComponent<PlayerCarry>() is { IsCarrying: true } ) return false;
		if ( Owner.WeaponDrawn && Owner.DominantGunplayHand == this ) return false;

		return true;
	}

	protected override void OnUpdate()
	{
		UpdateTrackedLocation();

		if ( _gripBlocked && !(Controller is { } c && c.Grip.Value > Deadzone) )
			_gripBlocked = false;

		if ( !CanUseHand() )
		{
			Target = null;

			// A weapon goes back in its pouch rather than falling, like when sitting down
			if ( IsLatched ) Stow();
			else StopGrabbing( true );
			return;
		}

		// A hover grab lets go once the hand moves away
		if ( CurrentGrabbable.IsValid() && CurrentGrabbable.GrabInput == GrabInputType.Hover
			&& CurrentGrabbable.GameObject.WorldPosition.Distance( WorldPosition ) > 3f )
		{
			StopGrabbing();
			return;
		}

		// Something else took it from us (it went into a gun)
		if ( CurrentGrabbable is not null && (!CurrentGrabbable.IsValid() || CurrentGrabbable.Hand != this) )
			CurrentGrabbable = null;

		// Someone else owns it now: they grabbed it at the same moment and won, or moved it with a tool
		if ( CurrentGrabbable.IsValid() && CurrentGrabbable.Interactable is { IsProxy: true } )
			StopGrabbing( true );

		var grabbable = TryFindGrabbable();
		Target = CurrentGrabbable.IsValid() ? null : grabbable;

		if ( IsLatched )
		{
			switch ( _toggle.Update( IsGripDown() ) )
			{
				case GripToggle.Outcome.Stow: Stow(); break;
				case GripToggle.Outcome.Drop: Drop(); break;
			}

			return;
		}

		if ( grabbable.IsValid() && IsDown( grabbable.GrabInput ) )
			StartGrabbing( grabbable );
		else
			StopGrabbing();
	}

	protected override void OnDestroy()
	{
		StopGrabbing( true );
	}

	void ITriggerListener.OnTriggerEnter( Collider other )
	{
		if ( other.GetComponent<IGrabbable>() is { } grabbable )
			_hovered.Add( grabbable );
	}

	void ITriggerListener.OnTriggerExit( Collider other )
	{
		if ( other.GetComponent<IGrabbable>() is { } grabbable )
			_hovered.Remove( grabbable );
	}
}
