public sealed partial class VRPlayer
{
	/// <summary>
	/// The Source mount's console variable for the arms drawn on its view models. Sandbox sets it to its own arms
	/// (see MountedHands.cs), which come as their own renderer: that's what lets the arms go and the weapon stay.
	/// </summary>
	const string ViewModelHandsVariable = "source1_viewmodel_hands";

	/// <summary>
	/// How long a new view model has to load and get its separate arms before it's given up on, in seconds.
	/// </summary>
	const float HeldViewModelPatience = 3f;

	/// <summary>
	/// The muzzle's direction is trusted up to this far off the view model's forward, in degrees. Past it, the
	/// attachment points somewhere else and the gun is simply held straight.
	/// </summary>
	const float MaxBarrelAngle = 25f;

	GameObject _seenViewModel;
	TimeSince _sinceViewModelSeen;
	BaseCombatWeapon _viewModelWeapon;
	BaseWeaponModel _heldViewModel;
	bool _viewModelShown;
	GameObject _hiddenWorldModel;
	Vector3 _muzzleInHand;
	float? _lensFov;
	VRViewModelEye _viewModelEye;

	/// <summary>
	/// Source view models are several times more detailed than the world models in the hand. Once a drawn weapon's
	/// view model has its arms as a separate renderer, it's held instead: arms hidden, its muzzle where the world
	/// model's is, barrel along the aim. Returns false when this one can't be, and should go.
	/// </summary>
	bool TryHoldViewModel( BaseCombatWeapon weapon )
	{
		var viewModel = weapon.ViewModel;
		if ( viewModel != _seenViewModel )
		{
			ReleaseHeldViewModel();
			_seenViewModel = viewModel;
			_sinceViewModelSeen = 0;
		}

		if ( string.IsNullOrEmpty( ConsoleSystem.GetValue( ViewModelHandsVariable ) ) ) return false;

		var model = viewModel.GetComponentInChildren<BaseWeaponModel>();
		var world = weapon.WorldModel.IsValid() ? weapon.WorldModel.GetComponentInChildren<BaseWeaponModel>() : null;
		var ready = model.IsValid() && model.Renderer.IsValid() && model.MuzzleGameObject.IsValid()
			&& world.IsValid() && world.MuzzleGameObject.IsValid();
		var shown = ready && FindViewModelArms( weapon ).Any();

		// Melee weapons have no muzzle, and some view models keep their gloves. Wait for them to load, then let them go
		if ( !shown && _sinceViewModelSeen > HeldViewModelPatience ) return false;

		if ( !ready || !WeaponDrawn )
		{
			HideViewModel( viewModel );
			return true;
		}

		_viewModelWeapon = weapon;
		_heldViewModel = model;
		_muzzleInHand = HeldWeaponTransform.PointToLocal( world.GetMuzzleTransform().Position );
		ViewModelEye.Eye ??= HeldWeaponTransform;

		if ( !shown )
		{
			viewModel.Tags.Add( "viewmodel" );
			return true;
		}

		_viewModelShown = true;
		viewModel.Tags.Remove( "viewmodel" );

		if ( _hiddenWorldModel != weapon.WorldModel ) ShowWorldModel();
		_hiddenWorldModel = weapon.WorldModel;
		SetWorldModelRendering( false );

		return true;
	}

	/// <summary>
	/// Keeps a view model that isn't held out of sight, where the camera excludes it, and stops placing it in the hand.
	/// </summary>
	void HideViewModel( GameObject viewModel )
	{
		viewModel.Tags.Add( "viewmodel" );
		ReleaseHeldViewModel();
	}

	/// <summary>
	/// Puts the held view model in the hand, after its weapon placed it against the eye we gave it. Also measures how
	/// far that placement was from the hand and how much the weapon's lens stretched it, so next frame's eye and field
	/// of view bring both to nothing, and the muzzle flashes it spawned while placing it are already where it ends up.
	/// </summary>
	void PlaceHeldViewModel()
	{
		if ( !_heldViewModel.IsValid() || !_viewModelWeapon.IsValid() ) return;

		var model = _heldViewModel;
		var root = model.GameObject;
		var placed = root.WorldTransform;
		var muzzle = model.GetMuzzleTransform();

		// Source stretches its view models to fake their own lens, by the ratio of the view's field of view to it
		var stretch = placed.Scale.y;
		if ( _lensFov is { } fov && stretch > 0.01f && MathF.Abs( stretch - 1f ) > 0.001f )
		{
			var tangent = MathF.Tan( fov.DegreeToRadian() * 0.5f ) / stretch;
			_lensFov = (2f * MathF.Atan( tangent )).RadianToDegree().Clamp( 1f, 179f );
		}

		var muzzleLocal = placed.PointToLocal( muzzle.Position );

		// A mirrored view model's attachments keep their unmirrored rotation
		var barrel = muzzle.Rotation.Forward;
		if ( model.Renderer.WorldScale.y < 0 )
		{
			var left = model.Renderer.WorldRotation.Left;
			barrel -= 2f * barrel.Dot( left ) * left;
		}

		var barrelLocal = placed.Rotation.Inverse * barrel;
		if ( Vector3.GetAngle( barrelLocal, Vector3.Forward ) > MaxBarrelAngle ) barrelLocal = Vector3.Forward;

		var hand = HeldWeaponTransform;
		var rotation = hand.Rotation * Rotation.LookAt( barrelLocal, Vector3.Up ).Inverse;
		var held = new Transform( hand.PointToWorld( _muzzleInHand ) - rotation * muzzleLocal, rotation );

		var eye = ViewModelEye;
		eye.Eye = held.ToWorld( placed.WithScale( 1f ).ToLocal( eye.Eye ?? hand ) );

		root.WorldTransform = held;

		// Tracers leave from the muzzle object, which the mount keeps outside the view model
		if ( model.MuzzleGameObject.IsValid() && !model.MuzzleGameObject.IsAncestor( root ) )
			model.MuzzleGameObject.WorldTransform = new Transform( held.PointToWorld( muzzleLocal ), Rotation.LookAt( rotation * barrelLocal, rotation.Up ) );

		ShowHeldViewModel();
	}

	/// <summary>
	/// Hides the arms, and moves the rest from the overlay into the world. On a screen the view model is drawn over
	/// everything so it never clips into walls, which in the hand would show it through them.
	/// </summary>
	void ShowHeldViewModel()
	{
		if ( !_viewModelShown ) return;

		var viewModel = _viewModelWeapon.ViewModel;
		foreach ( var arms in FindViewModelArms( _viewModelWeapon ) )
		{
			if ( arms.SceneObject.IsValid() ) arms.SceneObject.RenderingEnabled = false;
		}

		foreach ( var renderer in viewModel.GetComponentsInChildren<ModelRenderer>() )
		{
			if ( !renderer.RenderOptions.Overlay || IsViewModelArms( renderer ) ) continue;

			renderer.RenderOptions.Overlay = false;
			renderer.RenderOptions.Game = true;
		}
	}

	/// <summary>
	/// The field of view the main camera composes with while a view model is held, picked so the view model's lens
	/// doesn't stretch it. The headset draws its own, so it changes nothing we see. Null to leave the view alone.
	/// </summary>
	float? HeldViewModelFov( float fieldOfView )
	{
		if ( !_heldViewModel.IsValid() )
		{
			_lensFov = null;
			return null;
		}

		return _lensFov ??= fieldOfView;
	}

	/// <summary>
	/// The renderers drawing <see cref="ViewModelHandsVariable"/>'s arms on this weapon's view model. They can hang off
	/// the weapon rather than the view model when it's mirrored.
	/// </summary>
	IEnumerable<ModelRenderer> FindViewModelArms( BaseCombatWeapon weapon )
	{
		return weapon.GameObject.GetComponentsInChildren<ModelRenderer>().Where( IsViewModelArms );
	}

	static bool IsViewModelArms( ModelRenderer renderer )
	{
		var arms = ConsoleSystem.GetValue( ViewModelHandsVariable );
		var path = renderer.Model?.ResourcePath;
		if ( string.IsNullOrEmpty( arms ) || string.IsNullOrEmpty( path ) ) return false;

		if ( path.EndsWith( "_c", StringComparison.OrdinalIgnoreCase ) ) path = path[..^2];
		return string.Equals( path.Replace( '\\', '/' ), arms, StringComparison.OrdinalIgnoreCase );
	}

	void SetWorldModelRendering( bool rendering )
	{
		if ( !_hiddenWorldModel.IsValid() ) return;

		foreach ( var renderer in _hiddenWorldModel.GetComponentsInChildren<ModelRenderer>() )
		{
			if ( renderer.SceneObject.IsValid() ) renderer.SceneObject.RenderingEnabled = rendering;
		}
	}

	void ShowWorldModel()
	{
		SetWorldModelRendering( true );
		_hiddenWorldModel = null;
	}

	/// <summary>
	/// Stops holding a view model: the world model shows again and the camera's view goes back to the headset.
	/// </summary>
	void ReleaseHeldViewModel()
	{
		ShowWorldModel();
		_viewModelWeapon = null;
		_heldViewModel = null;
		_viewModelShown = false;
		_lensFov = null;

		if ( _viewModelEye.IsValid() ) _viewModelEye.Eye = null;
	}

	VRViewModelEye ViewModelEye
	{
		get
		{
			if ( _viewModelEye.IsValid() ) return _viewModelEye;

			var go = new GameObject( true, "VR view model eye" );
			go.NetworkMode = NetworkMode.Never;
			go.Flags |= GameObjectFlags.NotSaved;
			return _viewModelEye = go.AddComponent<VRViewModelEye>();
		}
	}

	void DestroyViewModelEye()
	{
		ReleaseHeldViewModel();
		_seenViewModel = null;

		if ( _viewModelEye.IsValid() ) _viewModelEye.GameObject.Destroy();
		_viewModelEye = null;
	}
}
