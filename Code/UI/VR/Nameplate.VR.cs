namespace Sandbox.UI;

partial class Nameplate
{
	protected override void OnPreRender()
	{
		base.OnPreRender();

		if ( !VRMode.IsActive ) return;

		// The engine's billboard follows the camera object, which in VR doesn't turn with the headset. Its own pre-render
		// runs first, so turn what's drawn towards the head instead, around the vertical axis only.
		if ( GetComponent<Sandbox.WorldPanel>()?.GetPanel() is not Sandbox.UI.WorldPanel drawn ) return;

		var toHead = (Input.VR.Head.Position - drawn.Position).WithZ( 0 );
		if ( toHead.IsNearlyZero() ) return;

		drawn.Rotation = Rotation.LookAt( toHead.Normal, Vector3.Up );
	}
}
