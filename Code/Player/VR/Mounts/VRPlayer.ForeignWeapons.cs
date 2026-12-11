public sealed partial class VRPlayer
{
	/// <summary>
	/// How far the dominant hand's aim is traced to find what a foreign weapon should hit.
	/// </summary>
	const float ForeignAimDistance = 4096f;

	/// <summary>
	/// The foreign weapon out in the dominant hand (see <see cref="ForeignWeapons.IsForeign"/>), or null when it's put
	/// away or the active weapon is one of ours.
	/// </summary>
	BaseCombatWeapon DrawnForeignWeapon => WeaponDrawn && HoldableWeapon is { } weapon && weapon.IsForeign() ? weapon : null;

	/// <summary>
	/// Where the engine's eyes look while a foreign weapon is drawn: at whatever the dominant hand points at. Those
	/// weapons aim from the eyes, and plenty read them directly instead of going through <see cref="BaseCombatWeapon.AimRay"/>,
	/// so turning the eyes is the one thing that points all of them where the hand does. Null to look with the headset.
	/// </summary>
	Angles? ForeignWeaponEyeAngles()
	{
		if ( !DrawnForeignWeapon.IsValid() ) return null;

		var aim = VRMode.DominantHand.AimTransform;
		var tr = Scene.Trace.Ray( aim.Position, aim.Position + aim.Rotation.Forward * ForeignAimDistance )
			.IgnoreGameObjectHierarchy( GameObject.Root )
			.Run();

		// Shots leave from the eyes, so they have to converge on the point the hand's aim dot shows
		var direction = tr.EndPosition - Controller.EyePosition;
		if ( direction.Length < 1f ) return null;

		return Rotation.LookAt( direction ).Angles().WithRoll( 0 );
	}

	/// <summary>
	/// The engine makes a view model for any weapon a player controller holds. A foreign weapon's would sit glued to the
	/// headset, and its muzzle flashes and tracers would come out of our face. It's held in the hand when its mount allows
	/// it (see <c>Source/VRPlayer.HeldViewModel.cs</c>), otherwise it goes as soon as it shows up, and the weapon falls back
	/// to its world model, the one in our hand.
	/// </summary>
	void UpdateForeignViewModel()
	{
		if ( !IsLocalVR ) return;
		if ( ActiveWeapon is not { } weapon || !weapon.IsForeign() || !weapon.ViewModel.IsValid() )
		{
			ReleaseHeldViewModel();
			return;
		}

		if ( TryHoldViewModel( weapon ) ) return;

		ReleaseHeldViewModel();
		weapon.ViewModel.Enabled = false;
		weapon.ViewModel.Destroy();
	}

	GameObject _boundWorldModel;
	Transform _worldModelBind;
	Transform _worldModelWritten;

	/// <summary>
	/// Puts a world model in the hand the way its weapon hung it off the hold bone, treating <paramref name="hand"/> as
	/// that bone. Some weapons place their world model themselves every frame (GoldSrc fits the grip to the palm): when
	/// its local transform isn't the one we left, the weapon moved it, and we follow its placement instead.
	/// </summary>
	void PlaceWorldModel( GameObject worldModel, Transform hand )
	{
		var local = worldModel.LocalTransform;
		if ( worldModel != _boundWorldModel || !SameTransform( local, _worldModelWritten ) )
		{
			_boundWorldModel = worldModel;
			_worldModelBind = local;
		}

		worldModel.WorldTransform = hand.ToWorld( _worldModelBind );
		_worldModelWritten = worldModel.LocalTransform;
	}

	static bool SameTransform( in Transform a, in Transform b ) =>
		a.Position.AlmostEqual( b.Position, 0.01f ) && a.Rotation.Distance( b.Rotation ) < 0.01f && a.Scale.AlmostEqual( b.Scale, 0.001f );
}
