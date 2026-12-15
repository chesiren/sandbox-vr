/// <summary>
/// On top of the weapon in the hand, above the tool gun's screen, for the screen HUD's <see cref="ToolInfoPanel"/> to sit on:
/// the tool's name and which buttons do what. It moves and turns with the weapon like a part of it.
/// </summary>
public sealed class VRToolHints : VRHudPanel
{
	/// <summary>
	/// How far above the weapon's aim line the panel's centre is, along the gun's up.
	/// </summary>
	[Property] public float Height { get; set; } = 4.5f;

	/// <summary>
	/// How far back from the aim point the panel's centre is, towards the player.
	/// </summary>
	[Property] public float Back { get; set; } = 2f;

	/// <summary>
	/// How far the panel leans back from upright, in degrees, so it faces the eyes with the gun held level.
	/// </summary>
	[Property] public float Tilt { get; set; } = 30f;

	/// <summary>
	/// How wide the panel is, in world units.
	/// </summary>
	[Property] public float Width { get; set; } = 12f;

	protected override Vector2 PanelPixels => new( 1200, 600 );

	// The buttons it lists do nothing while the tool's in the pouch, or while a menu hides it from the hand
	protected override float Visibility => VRPlayer.Local is { } vr && (vr.WeaponStowed || vr.MenuHidesWeapon) ? 0f : 1f;

	protected override void Place( Transform head )
	{
		// The pose the weapon's placed from, see VRPlayer.PlaceHeldWeapon
		var hand = VRPlayer.Local?.Aim ?? VRMode.DominantHand.AimTransform;
		var position = hand.Position + hand.Rotation.Up * Height - hand.Rotation.Forward * Back;
		var facing = Rotation.LookAt( -hand.Rotation.Forward, hand.Rotation.Up ) * Rotation.FromPitch( -Tilt );

		PlaceAt( position, facing, Width );
	}
}
