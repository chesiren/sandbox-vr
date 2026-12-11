/// <summary>
/// Moves the main camera's view, for the modifiers right after it, to the eye a hand-held view model needs. Mounted
/// weapons place their view model and its effects against the view they see, so they all land in the hand.
/// <see cref="VRPlayer"/> puts the headset back at the end of the chain.
/// </summary>
public sealed class VRViewModelEye : Component, ICameraModifier
{
	/// <summary>
	/// The view the weapons see, or null to leave it alone.
	/// </summary>
	public Transform? Eye { get; set; }

	// Just before the engine's weapons, which take their view model's placement at 200
	int ICameraModifier.CameraOrder => 199;

	void ICameraModifier.ModifyCamera( CameraComponent camera, ref CameraView view )
	{
		if ( Eye is not { } eye || camera != Scene.Camera ) return;

		view.Position = eye.Position;
		view.Rotation = eye.Rotation;
	}
}
