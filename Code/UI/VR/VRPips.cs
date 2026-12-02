/// <summary>
/// Where the inspect pips go in VR. <see cref="PipOverlay"/> places them on the screen, which a headset doesn't have: here
/// they go on a panel that stays in front of the eyes, each on the line of sight to its object, so it looks like it sits
/// on it. The laser of the dominant hand stands in for the crosshair, see <see cref="Pointer"/>.
/// </summary>
public sealed class VRPips : VRHudPanel
{
	/// <summary>
	/// How far in front of the eyes the panel floats.
	/// </summary>
	[Property] public float Distance { get; set; } = 40f;

	/// <summary>
	/// How much of the view the panel covers across, in degrees. Pips outside it aren't shown.
	/// </summary>
	[Property, Range( 60f, 150f )] public float Field { get; set; } = 110f;

	protected override Vector2 PanelPixels => new( 2200, 1650 );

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

	/// <summary>
	/// How far along the laser the pointer is. The hand is away from the eyes, so seen from them a point on the laser moves
	/// with its depth: slipping off the edge of a small prop onto the wall behind would throw the pointer off the pip.
	/// Eased, and no further than pips are shown.
	/// </summary>
	void UpdateLaserDepth()
	{
		if ( VRPlayer.Local is not { } vr ) return;

		var tr = Scene.Trace.Ray( vr.Aim.ForwardRay, PipPanel.MaxDistance )
			.IgnoreGameObjectHierarchy( vr.GameObject.Root )
			.WithoutTags( "trigger", "player" )
			.Run();

		_laserDepth = _laserDepth.LerpTo( tr.Distance, 1f - MathF.Exp( -DepthSpeed * Time.Delta ) );
	}

	protected override void Place( Transform head )
	{
		Eye = head.Position;
		View = head.Rotation;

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
