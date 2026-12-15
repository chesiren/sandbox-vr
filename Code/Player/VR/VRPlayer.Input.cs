using Sandbox.VR;

public sealed partial class VRPlayer
{
	/// <summary>
	/// While true, the dominant trigger clicks UI instead of firing: a menu is open or the laser is on the HUD. With
	/// <see cref="ToolgunInMenu"/>, only while the laser is on the menu.
	/// </summary>
	public bool PointingAtUI => IsLocalVR && (VRHud.IsPointing || (SpawnMenuHost.IsOpen && !ToolgunInMenu) || VRKeyboard.IsOpen);

	/// <summary>
	/// The spawn or inspect menu is up with the tool gun out. The tool gun then works on the world around the menu, and
	/// stays in the hand, so a tool can be picked and used without closing the menu.
	/// </summary>
	public bool ToolgunInMenu => IsLocalVR && SpawnMenuHost.IsOpen && InspectCursor.ActiveWeapon is Toolgun;

	/// <summary>
	/// The weapon wheel is open, see <see cref="VRWeaponWheel"/>. The stick neither turns nor jumps while the hand picks.
	/// </summary>
	public bool WheelOpen { get; set; }

	/// <summary>
	/// The dominant stick is held down, which holds the weapon wheel open.
	/// </summary>
	public bool WheelHeld { get; private set; }

	/// <summary>
	/// The other stick was clicked during this hold of <see cref="WheelHeld"/>: both together are noclip, so the wheel stays shut.
	/// </summary>
	public bool WheelCancelled { get; private set; }

	bool _triggerDown;

	/// <summary>
	/// Presses the game's existing actions from the controllers, so weapons, tools, menus and the engine's
	/// use/press all work in VR without knowing about it.
	/// <list type="bullet">
	/// <item>Dominant hand: trigger fires (attack1), B is attack2, A reloads, grip uses/carries (held to carry,
	/// letting go throws with the swing; B turns what's carried with the wrist), stick held down opens the weapon
	/// wheel, stick turns, up jumps, down crouches.</item>
	/// <item>Off hand: stick moves (or aims teleport/shift), stick click runs, A holds the spawn menu or the inspect
	/// menu, whichever was up last, B undoes. Both stick clicks together toggle noclip.</item>
	/// <item>Voice chat is an open microphone, muted from the back of the watch, see <see cref="MicMuted"/>.</item>
	/// <item>Seated: dominant trigger accelerates, off hand trigger brakes and reverses, off hand stick steers, see
	/// <see cref="DriveInput"/>. Stick up is the handbrake, B is attack1 (the horn, the seat's weapons), A is attack2.</item>
	/// </list>
	/// </summary>
	internal void MapInput()
	{
		if ( !IsLocalVR ) return;

		var main = VRMode.DominantHand;
		var off = VRMode.OffHand;

		// The view never turns from look input in VR, so look input is free to carry the hand's twist: the physgun
		// and tools rotate what they hold with it, exactly as they do with the mouse.
		Input.AnalogLook = HandLookDelta( main );
		Input.AnalogMove = default;
		Input.MouseWheel = default;

		_triggerDown = Hysteresis( _triggerDown, main.Trigger.Value );

		// Holding the trigger, the stick pushes and pulls (the scroll wheel) instead of jumping and crouching
		if ( _triggerDown && !Player.IsSeated )
		{
			if ( MathF.Abs( main.Joystick.Value.y ) > 0.3f )
				Input.MouseWheel = new Vector2( 0, main.Joystick.Value.y * Time.Delta * 10f );

			_stickUpLatched = _stickDownLatched = true;
		}

		// Driving, the trigger's the accelerator (see DriveInput) - left on attack1 it honks the horn and fires the
		// seat's weapons with every push, so those move to the buttons. The menus still click with it.
		var driving = Player.IsSeated && !SpawnMenuHost.IsOpen;

		// A hand holding a physical gun works the gun with its buttons, see VRPlayer.Gunplay. The HUD's laser still
		// clicks with the trigger.
		var mainGunplay = !driving && !PointingAtUI && HoldsGunplay( DominantGunplayHand );
		var mainTrigger = !driving && !PointingAtUI && TriggerTakenByGunplay( DominantGunplayHand );
		var offGun = HoldsGun( OffGunplayHand );

		UpdateWeaponDraw( main );

		// A weapon in its pouch doesn't fire. The HUD's laser still clicks with these, Player keeps them from the weapon
		// while it's on the UI
		var stowed = !driving && !PointingAtUI && WeaponStowed;
		Press( "attack1", driving ? main.ButtonB.IsPressed : _triggerDown && !mainTrigger && !stowed );
		Press( "attack2", driving ? main.ButtonA.IsPressed : main.ButtonB.IsPressed && !mainGunplay && !stowed );

		Press( "reload", !driving && main.ButtonA.IsPressed && !mainGunplay && !stowed );
		Press( "drop", _dropWeapon );
		_dropWeapon = false;

		// Only a hand without a weapon picks up props: not one taking hold of a gun, a magazine or a round, nor the hand
		// holding the inventory weapon, whose grip puts it away
		var mainUse = _mainGripDown && !_mainGripSpent && !WeaponDrawn && !GripTakenByGunplay( DominantGunplayHand );
		Press( "use", mainUse || (off.Grip.Value > 0.6f && !GripTakenByGunplay( OffGunplayHand )) );

		// A stick clicked with that hand in the grenade pouch picks the kind of grenade instead
		var grenadeStick = UpdateGrenadeChoice( main.JoystickPress.IsPressed, off.JoystickPress.IsPressed );
		UpdateStickClicks( main, off );
		UpdateWheelHold( main.JoystickPress.IsPressed && !grenadeStick.Main, off.JoystickPress.IsPressed );

		Press( "run", off.JoystickPress.IsPressed && !main.JoystickPress.IsPressed && !offGun && !grenadeStick.Off );
		// The spawn menu and the inspector share A, each has a button over to the other - see SpawnMenuHost.ShowVRMenu
		Press( "spawnmenu", off.ButtonA.IsPressed && !offGun );
		Press( "inspectmenu", false );
		UpdateMicrophone();
		Press( "undo", off.ButtonB.IsPressed && !offGun );
		Press( "noclip", main.JoystickPress.IsPressed && off.JoystickPress.IsPressed );
		Press( "score", VRHud.ScoreboardOpen );

		// SteamVR also presses the engine's gamepad bindings from the controllers - pushing the stick to turn hit
		// the d-pad weapon cycling. Hold those up.
		Press( "slotnext", false );
		Press( "slotprev", false );
		Press( "view", false );
		Press( "duck", false );

		// The stick held down for the wheel shouldn't turn or jump, and a menu scrolls with it, see WorldInput
		var stick = WheelOpen || SpawnMenuHost.IsOpen || VRKeyboard.IsOpen ? Vector2.Zero : main.Joystick.Value;
		UpdateTurning( stick );
		UpdateJumpAndCrouch( stick );

		if ( Input.Pressed( "jump" ) && Controller.IsOnGround && !Player.IsNoclipping && !Player.IsSeated )
		{
			Controller.Jump( Vector3.Up * Controller.JumpSpeed );
			Controller.OnJumped();
		}
		UpdateLocomotionInput( off );
	}

	/// <summary>
	/// The engine only looks for what's in front of the eyes, and presses it with use, while it's driving the view
	/// itself - which we turned off. Without this nothing can be used in VR: seats, buttons, doors. Runs after
	/// <see cref="Player"/>'s input pass, where the engine would, so carrying something still keeps use from it.
	/// </summary>
	internal void UpdatePressing()
	{
		if ( !IsLocalVR ) return;

		Controller.UpdateLookAt();
	}

	/// <summary>
	/// Is the microphone muted? VR voice chat is otherwise always open. Lasts for the session, toggled from
	/// <see cref="VRWatchBack"/>.
	/// </summary>
	public static bool MicMuted { get; set; }

	Voice _voice;

	/// <summary>
	/// Opens the microphone unless it's muted. The player's own voice preference still wins over the component, so with
	/// push to talk set there, the voice action is held down too.
	/// </summary>
	void UpdateMicrophone()
	{
		if ( !_voice.IsValid() ) _voice = Player.GetComponentInChildren<Voice>( true );

		if ( _voice.IsValid() )
		{
			_voice.Mode = Voice.ActivateMode.Manual;
			_voice.IsListening = !MicMuted;
		}

		Press( "voice", !MicMuted );
	}

	void PlayerController.IEvents.StartPressing( Component target )
	{
		if ( IsLocalVR ) VRMode.PulseGrip();
	}

	/// <summary>
	/// Once the other stick's been clicked the hold is spoiled until the stick's let go, and letting go after a noclip
	/// never picks a weapon, whichever stick comes up first.
	/// </summary>
	void UpdateWheelHold( bool down, bool otherDown )
	{
		WheelHeld = down;

		if ( !down ) WheelCancelled = false;
		else if ( otherDown ) WheelCancelled = true;
	}

	static bool Hysteresis( bool down, float value ) => down ? value > 0.4f : value > 0.6f;

	bool _mainClickDown;
	bool _mainClickWheel;
	TimeSince _sinceMainClick;
	bool _offClickDown;
	bool _mainClicked;
	bool _offClicked;

	/// <summary>
	/// Was the stick of <paramref name="controller"/> clicked this frame? Holding the dominant stick down opens the weapon
	/// wheel even with a gun in hand, so that one only counts as clicked when it's let go quickly without opening it.
	/// Guns use it for their laser and rocket guidance.
	/// </summary>
	public bool StickClicked( VRController controller ) => controller == VRMode.DominantHand ? _mainClicked : controller == VRMode.OffHand && _offClicked;

	void UpdateStickClicks( VRController main, VRController off )
	{
		var mainDown = main.JoystickPress.IsPressed;
		if ( mainDown && !_mainClickDown )
		{
			_sinceMainClick = 0;
			_mainClickWheel = false;
		}

		if ( WheelOpen ) _mainClickWheel = true;

		_mainClicked = !mainDown && _mainClickDown && !_mainClickWheel && _sinceMainClick < 0.3f;
		_mainClickDown = mainDown;

		var offDown = off.JoystickPress.IsPressed;
		_offClicked = offDown && !_offClickDown;
		_offClickDown = offDown;
	}

	/// <summary>
	/// How far the controllers push whatever we're sitting in, the same as a gamepad's triggers and left stick. The
	/// triggers click a menu while one's open, rather than driving off.
	/// </summary>
	internal (float Forward, float Backward, float Steer) DriveInput
	{
		get
		{
			var steer = VRMode.OffHand.Joystick.Value.x;
			if ( SpawnMenuHost.IsOpen ) return (0f, 0f, steer);

			return (VRMode.DominantHand.Trigger.Value, VRMode.OffHand.Trigger.Value, steer);
		}
	}

	Angles? _lastHandAngles;

	/// <summary>
	/// How much the hand turned since last frame, in the play area's space so turning the player doesn't count.
	/// </summary>
	Angles HandLookDelta( VRController hand )
	{
		var angles = Input.VR.Anchor.ToLocal( hand.AimTransform ).Rotation.Angles();
		var last = _lastHandAngles ?? angles;
		_lastHandAngles = angles;

		return new Angles( angles.pitch - last.pitch, Angles.NormalizeAngle( angles.yaw - last.yaw ), 0 );
	}

	readonly HashSet<string> _actionsDown = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>
	/// Sets an action down or up for this frame, along with what it was last frame. SetAction alone reports the
	/// action as freshly pressed every frame it's set, so holding a button cycled weapons, refired semi-auto
	/// guns and toggled carrying every frame.
	/// </summary>
	void Press( string action, bool down )
	{
		Input.SetLastAction( action, _actionsDown.Contains( action ) );
		Input.SetAction( action, down );

		if ( down ) _actionsDown.Add( action );
		else _actionsDown.Remove( action );
	}

	readonly HashSet<string> _fixedActionsDown = new( StringComparer.OrdinalIgnoreCase );

	/// <summary>
	/// Presses the same actions for the fixed update, with its own edges. What's set in the update doesn't reach it,
	/// and that's where the host reads a driver's actions: the handbrake, boost, seated weapons.
	/// </summary>
	internal void MapFixedInput()
	{
		if ( !IsLocalVR ) return;

		foreach ( var action in _actionsDown )
		{
			Input.SetLastAction( action, _fixedActionsDown.Contains( action ) );
			Input.SetAction( action, true );
		}

		foreach ( var action in _fixedActionsDown.Except( _actionsDown, StringComparer.OrdinalIgnoreCase ) )
		{
			Input.SetLastAction( action, true );
			Input.SetAction( action, false );
		}

		_fixedActionsDown.Clear();
		_fixedActionsDown.UnionWith( _actionsDown );
	}

	bool _stickUpLatched;
	bool _stickDownLatched;
	bool _crouchToggled;

	void UpdateJumpAndCrouch( Vector2 stick )
	{
		// Stick y is up-positive; jump is held while the stick is up, so it only jumps once per push
		if ( stick.y > 0.7f && MathF.Abs( stick.x ) < 0.5f )
		{
			Press( "jump", !_stickUpLatched || _actionsDown.Contains( "jump" ) );
			_stickUpLatched = true;
		}
		else
		{
			Press( "jump", false );
			if ( stick.y < 0.3f ) _stickUpLatched = false;
		}

		// A firm push down, not the wobble of clicking the stick to change weapon
		if ( stick.y < -0.85f && MathF.Abs( stick.x ) < 0.4f && !VRMode.DominantHand.JoystickPress.IsPressed )
		{
			if ( !_stickDownLatched )
				_crouchToggled = !_crouchToggled;

			_stickDownLatched = true;
		}
		else if ( stick.y > -0.3f )
		{
			_stickDownLatched = false;
		}
	}

	/// <summary>
	/// Crouching from the stick toggle, or because the player physically crouched.
	/// </summary>
	bool WantsDuck
	{
		get
		{
			if ( _crouchToggled ) return true;

			var settings = VRSettings.Current;
			var standingEye = _standingHeight > 0f ? _standingHeight : Controller.BodyHeight - _defaultEyeDistance;
			var headHeight = Head.Position.z - WorldPosition.z;
			return headHeight < standingEye * settings.PhysicalCrouchFraction;
		}
	}

	bool _snapLatched;

	void UpdateTurning( Vector2 stick )
	{
		var settings = VRSettings.Current;

		if ( settings.Turn == VRSettings.TurnType.Snap )
		{
			if ( MathF.Abs( stick.x ) > 0.7f )
			{
				if ( !_snapLatched )
					Turn( -MathF.Sign( stick.x ) * settings.SnapAngle );

				_snapLatched = true;
			}
			else if ( MathF.Abs( stick.x ) < 0.3f )
			{
				_snapLatched = false;
			}
		}
		else if ( MathF.Abs( stick.x ) > 0.2f )
		{
			Turn( -stick.x * settings.SmoothTurnSpeed * Time.Delta );
		}
	}
}
