public sealed partial class RpgProjectile
{
	/// <summary>
	/// Fires the rocket with no <see cref="RpgWeapon"/> behind it, for a launcher held in VR, which steers it itself with
	/// <see cref="UpdateWithTarget"/>. Host only.
	/// </summary>
	internal void LaunchFromHand( Vector3 direction, float speed )
	{
		LaunchDirection = direction.Normal;
		MotorSpeed = speed;
		UpdateDirection( direction, 300f );
	}

	/// <summary>
	/// Turns the rocket towards a target, the same way an <see cref="RpgWeapon"/> guides its own. Meant to be called continuously.
	/// </summary>
	[Rpc.Host]
	internal void UpdateWithTarget( Vector3 target )
	{
		// It's still clearing the barrel
		if ( !Ignited ) return;

		var velocity = Rigidbody.Velocity;
		var blend = 1 - MathF.Pow( 0.875f, Time.Delta / 0.015f );
		var direction = Vector3.Lerp( velocity.Normal, (target - WorldPosition).Normal, blend ).Normal;
		UpdateDirection( direction, velocity.Length );
	}
}
