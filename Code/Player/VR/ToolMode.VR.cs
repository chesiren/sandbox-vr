public abstract partial class ToolMode
{
	/// <summary>
	/// Called every frame in place of <see cref="OnControl"/> while a VR menu has the trigger. The tool gets no control
	/// then, so what it shows in the world (grids, outlines) would stay frozen where it last aimed: hide it until
	/// control comes back.
	/// </summary>
	protected internal virtual void OnVRMenuPause()
	{
		_snapHeld = false;
		_snapSelection = default;
		_lockedSnapPlane = default;
		SnapGrid?.Hide();
	}
}
