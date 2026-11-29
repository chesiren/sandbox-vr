/// <summary>
/// A grip worked as a toggle: one squeeze takes hold of a weapon, and it stays held with the grip let go. The next
/// squeeze puts it away, or drops it if the grip stays down for <see cref="DropHoldTime"/>.
/// </summary>
public sealed class GripToggle
{
	public enum Outcome
	{
		/// <summary>
		/// Keeps holding.
		/// </summary>
		None,

		/// <summary>
		/// A short squeeze: back in its pouch.
		/// </summary>
		Stow,

		/// <summary>
		/// The grip held down: let go of, into the world.
		/// </summary>
		Drop
	}

	/// <summary>
	/// How long the grip has to stay down to drop the weapon rather than put it away, in seconds.
	/// </summary>
	public const float DropHoldTime = 1f;

	bool _wasDown;
	bool _pressing;
	TimeSince _sincePress;

	/// <summary>
	/// How far through holding the grip down to drop, from 0 to 1. 0 when the grip isn't being held for it.
	/// </summary>
	public float DropProgress => _pressing ? ((float)_sincePress / DropHoldTime).Clamp( 0f, 1f ) : 0f;

	/// <summary>
	/// Starts over as the weapon's taken hold of. The squeeze that took it doesn't count, only the next one.
	/// </summary>
	public void Begin( bool down )
	{
		_wasDown = down;
		_pressing = false;
	}

	public Outcome Update( bool down )
	{
		var pressed = down && !_wasDown;
		var released = !down && _wasDown;
		_wasDown = down;

		if ( pressed )
		{
			_pressing = true;
			_sincePress = 0;
		}

		if ( !_pressing ) return Outcome.None;

		if ( down && _sincePress >= DropHoldTime )
		{
			_pressing = false;
			return Outcome.Drop;
		}

		if ( released )
		{
			_pressing = false;
			return Outcome.Stow;
		}

		return Outcome.None;
	}
}
