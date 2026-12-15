using Sandbox.UI;

/// <summary>
/// Where the inspect pips go in VR. <see cref="PipOverlay"/> places them on the screen, which a headset doesn't have: here
/// they're laid out on a panel that stays in front of the eyes, then each pip is pushed out along the line of sight to the
/// depth of its object, see <see cref="PlacePip"/>. The laser of the dominant hand stands in for the crosshair, see
/// <see cref="Pointer"/>.
/// </summary>
public sealed class VRPips : VRHudPanel
{
	/// <summary>
	/// How close to the eyes a pip, or the panel, can come.
	/// </summary>
	[Property] public float NearDistance { get; set; } = 16f;

	/// <summary>
	/// How far away a pip is drawn at its normal size. Nearer ones are bigger and further ones smaller, see
	/// <see cref="PlacePip"/>.
	/// </summary>
	[Property] public float SizeDistance { get; set; } = 120f;

	/// <summary>
	/// How far in front of the eyes the panel floats: at the nearest pip, so the wires drawn on it between pips are in front
	/// of their objects. Eased.
	/// </summary>
	public float Distance { get; private set; } = 40f;

	/// <summary>
	/// How far from a control, in the overlay's pixels, the laser still picks it. The aimed one holds on twice as far.
	/// </summary>
	internal const float AimReach = 12f;

	/// <summary>
	/// How much of the view the panel covers across, in degrees. Pips outside it aren't shown.
	/// </summary>
	[Property, Range( 60f, 150f )] public float Field { get; set; } = 110f;

	protected override Vector2 PanelPixels => new( 1650, 1240 );

	/// <summary>
	/// The panel, while in VR.
	/// </summary>
	public static VRPips Current
	{
		get
		{
			if ( !VRMode.IsActive ) return null;
			var pips = Game.ActiveScene?.Get<VRPips>();
			return pips.IsValid() && pips.Panel is not null ? pips : null;
		}
	}

	/// <summary>
	/// Where the eyes were when the panel was placed, the point pips are projected from.
	/// </summary>
	public Vector3 Eye { get; private set; }

	/// <summary>
	/// Which way the eyes were looking when the panel was placed.
	/// </summary>
	public Rotation View { get; private set; } = Rotation.Identity;

	/// <summary>
	/// The panel's size in the same pixels <see cref="ToPixels"/> returns, the screen size for the pips.
	/// </summary>
	public Vector2 Size => Panel?.Box.Rect.Size ?? PanelPixels;

	/// <summary>
	/// Where the dominant hand points, on the panel: the point the laser reaches in the world, seen from the eyes, see
	/// <see cref="UpdateLaserDepth"/>.
	/// </summary>
	public Vector2 Pointer
	{
		get
		{
			if ( VRPlayer.Local is not { } vr ) return Size * 0.5f;

			var ray = vr.Aim.ForwardRay;
			return ToPixels( ray.Position + ray.Forward * _laserDepth, out _ );
		}
	}

	/// <summary>
	/// How quickly the laser's depth follows what it hits, see <see cref="UpdateLaserDepth"/>.
	/// </summary>
	const float DepthSpeed = 8f;

	float _laserDepth = PipPanel.MaxDistance;
	float? _aimDepth;
	float _nearest = float.PositiveInfinity;
	LineRenderer _dot;

	/// <summary>
	/// Tells the panel the depth of the pip the laser is on, or null when it's on none. Called every frame the pips are up,
	/// see <see cref="UpdateLaserDepth"/>.
	/// </summary>
	internal void Aim( float? depth ) => _aimDepth = depth;

	/// <summary>
	/// How far along the laser the pointer is. The hand is away from the eyes, so seen from them a point on the laser moves
	/// with its depth: slipping off the edge of a small prop onto the wall behind would throw the pointer off the pip. On a
	/// pip, the laser ends at the pip's depth, so the pointer stays on its controls and the dot sits on them. Eased, and no
	/// further than pips are shown.
	/// </summary>
	void UpdateLaserDepth()
	{
		var aimed = _aimDepth;
		_aimDepth = null;

		if ( VRPlayer.Local is not { } vr )
		{
			UpdateDot( null );
			return;
		}

		var ray = vr.Aim.ForwardRay;
		var tr = Scene.Trace.Ray( ray, PipPanel.MaxDistance )
			.IgnoreGameObjectHierarchy( vr.GameObject.Root )
			.WithoutTags( "trigger", "player" )
			.Run();

		var target = tr.Distance;
		var along = Vector3.Dot( ray.Forward, View.Forward );
		if ( aimed is { } depth && along > 0.1f )
			target = Math.Clamp( (depth - Vector3.Dot( ray.Position - Eye, View.Forward )) / along, 0f, PipPanel.MaxDistance );

		_laserDepth = _laserDepth.LerpTo( target, 1f - MathF.Exp( -DepthSpeed * Time.Delta ) );
		UpdateDot( aimed.HasValue ? ray.Position + ray.Forward * _laserDepth : null );
	}

	/// <summary>
	/// Puts a dot where the laser meets the pip it's on, so it's plain which pip and which control it's picking.
	/// </summary>
	void UpdateDot( Vector3? point )
	{
		if ( point is not { } at )
		{
			if ( _dot.IsValid() ) _dot.Enabled = false;
			return;
		}

		if ( !_dot.IsValid() )
		{
			var go = new GameObject( true, "VR Pips Dot" );
			go.Flags |= GameObjectFlags.NotNetworked | GameObjectFlags.NotSaved;
			go.SetParent( GameObject );

			_dot = go.AddComponent<LineRenderer>();
			_dot.UseVectorPoints = true;
			_dot.CastShadows = false;
			_dot.Opaque = false;
			_dot.StartCap = SceneLineObject.CapStyle.Rounded;
			_dot.EndCap = SceneLineObject.CapStyle.Rounded;
		}

		// The same size seen from any distance
		var distance = at.Distance( Eye );
		_dot.Enabled = true;
		_dot.Color = Color.White;
		_dot.Width = MathF.Max( 0.3f, distance * 0.012f );
		_dot.VectorPoints = new List<Vector3> { at, at - View.Forward * 0.01f };
	}

	/// <summary>
	/// How far in front of the eyes a pip for something in these bounds goes: just in front of it, as world panels are
	/// depth tested and one inside its object would be hidden by it.
	/// </summary>
	internal float DepthOf( BBox bounds )
	{
		var depth = Vector3.Dot( bounds.ClosestPoint( Eye ) - Eye, View.Forward );
		return MathF.Max( depth - MathF.Max( 2f, depth * 0.05f ), NearDistance );
	}

	/// <summary>
	/// Moves a pip laid out on the panel out to its depth, along the line of sight from the eyes and grown to match, so it
	/// stays where it was seen from between them but each eye sees it at its object. Its caption, controls and leaders come
	/// with it. Nearer pips are drawn bigger, as they would be on the object.
	/// </summary>
	internal void PlacePip( PipPanel pip, Panel icon, Vector2 translation, float depth )
	{
		_nearest = MathF.Min( _nearest, depth );

		// Sized from the ones in PipPanel.cs.scss
		var size = Math.Clamp( MathF.Sqrt( SizeDistance / depth ), 0.6f, 1.6f );
		var diameter = MathF.Round( (pip.HasClass( "active" ) ? 36f : 18f) * size );
		if ( pip.Style.Width?.Value != diameter )
		{
			pip.Style.Width = diameter;
			pip.Style.Height = diameter;
			pip.Style.Left = -diameter * 0.5f;
			pip.Style.Top = -diameter * 0.5f;
			icon.Style.FontSize = MathF.Round( 24f * size );
		}

		// The eyes in the panel's pixels, the depth axis pointing at them, as the world panel maps pixels to the world
		var eye = WorldTransform.PointToLocal( Eye ) / Sandbox.UI.WorldPanel.ScreenToWorldScale;
		var eyePixels = new Vector3( eye.y, -eye.z, eye.x );

		var placed = Matrix.CreateTranslation( new Vector3( translation, 0 ) ) * Matrix.CreateScale( new Vector3( depth / Distance ), eyePixels );

		// The panel applies a transform around its origin, undo that
		var rect = pip.Box.Rect;
		var origin = new Vector3(
			rect.Left + (pip.ComputedStyle?.TransformOriginX?.GetPixels( rect.Width ) ?? rect.Width * 0.5f),
			rect.Top + (pip.ComputedStyle?.TransformOriginY?.GetPixels( rect.Height ) ?? rect.Height * 0.5f),
			0 );

		var transform = new PanelTransform();
		transform.AddMatrix3D( Matrix.CreateTranslation( origin ) * placed * Matrix.CreateTranslation( -origin ) );
		pip.Style.Transform = transform;
	}

	protected override void Place( Transform head )
	{
		Eye = head.Position;
		View = head.Rotation;

		// The nearest pip placed last frame, none when they're not up
		var nearest = float.IsFinite( _nearest ) ? _nearest : 40f;
		_nearest = float.PositiveInfinity;
		Distance = Distance.LerpTo( MathF.Max( nearest, NearDistance ), 1f - MathF.Exp( -DepthSpeed * Time.Delta ) );

		var position = head.Position + head.Rotation.Forward * Distance;
		var width = 2f * Distance * MathF.Tan( MathX.DegreeToRadian( Field * 0.5f ) );

		PlaceAt( position, Rotation.LookAt( head.Position - position, head.Rotation.Up ), width );

		// The panel hangs from its top left corner, see OnUpdate
		var half = PanelPixels * 0.5f * Sandbox.UI.WorldPanel.ScreenToWorldScale;
		WorldPosition = WorldTransform.PointToWorld( new Vector3( 0, -half.x, half.y ) );
	}

	protected override void OnUpdate()
	{
		UpdateLaserDepth();

		// The pips are laid out from the screen's top left corner, so the panel's pixels have to start there too
		if ( GetComponent<Sandbox.WorldPanel>() is { } world )
		{
			world.HorizontalAlign = Sandbox.WorldPanel.HAlignment.Left;
			world.VerticalAlign = Sandbox.WorldPanel.VAlignment.Top;
		}

		// The pips' look follows the HUD theme, like the menus, see SpawnMenuHost
		Panel?.FindRootPanel()?.SetClass( "sandbox-light", GamePreferences.Theme == InterfaceTheme.Light );
	}

	/// <summary>
	/// Where a point in the world shows on the panel, seen from the eyes, in the same pixels as
	/// <see cref="CameraComponent.PointToScreenPixels(Vector3, out bool)"/>.
	/// </summary>
	public Vector2 ToPixels( Vector3 world, out bool behind )
	{
		var forward = WorldRotation.Forward;
		var toPoint = world - Eye;
		var depth = Vector3.Dot( toPoint, -forward );
		behind = depth <= 0.01f;

		// Something behind the eyes goes to the far side, the caller pins it to the edge facing it
		if ( behind ) toPoint = -toPoint;
		depth = MathF.Max( MathF.Abs( depth ), 0.01f );

		var onPanel = Eye + toPoint * (Distance / depth);
		var local = WorldTransform.PointToLocal( onPanel );

		// The same mapping as the engine's world panel, from its centre in panel pixels
		var pixels = new Vector2( local.y, -local.z ) / Sandbox.UI.WorldPanel.ScreenToWorldScale;
		return pixels - (Panel?.Box.Rect.Position ?? -PanelPixels * 0.5f);
	}
}
