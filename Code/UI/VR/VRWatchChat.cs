/// <summary>
/// Holds <see cref="VRChat"/> just above the back of the watch, on the far side of its buttons. A panel of its own, so the
/// chat never runs into the kill feed or the voices however long they get. Shows and takes the laser along with
/// <see cref="VRWatchBack"/>.
/// </summary>
public sealed class VRWatchChat : VRHudPanel
{
	/// <summary>
	/// Space between the back of the watch and this panel, in world units.
	/// </summary>
	[Property] public float Gap { get; set; } = 0.2f;

	protected override Vector2 PanelPixels => new( 1000, 800 );

	float _visibility;

	protected override float Visibility => _visibility;

	protected override void Place( Transform head )
	{
		if ( Scene.Get<VRWatchBack>() is not { } back ) return;

		var pose = back.FacePose();
		// Same width in pixels as the back of the watch, so the same scale
		var height = PanelPixels.y * back.WorldScale.x * Sandbox.UI.WorldPanel.ScreenToWorldScale;
		var position = pose.Position + pose.Rotation.Up * ((back.Height + height) * 0.5f + Gap);

		PlaceAt( position, pose.Rotation, back.Width );

		_visibility = back.Shown;
		InteractionRange = back.Shown > 0.5f ? 2000f : 0f;
	}
}
