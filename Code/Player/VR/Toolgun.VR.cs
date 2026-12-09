public partial class Toolgun
{
	/// <summary>
	/// The mode put away while the tool gun's in a VR player's weapon pouch, given back when it comes out.
	/// </summary>
	ToolMode _stowedMode;

	/// <summary>
	/// Turns the tool mode off while the tool gun's in a VR player's weapon pouch, so its previews and grids don't show for a
	/// tool that isn't in the hand. Every mode clears what it draws when it's disabled. True while it's put away.
	/// </summary>
	bool UpdateVRStow()
	{
		if ( VRPlayer.Local is { WeaponStowed: true } )
		{
			if ( GetCurrentMode() is { } mode )
			{
				_stowedMode = mode;
				mode.Enabled = false;
			}

			return true;
		}

		RestoreStowedMode();
		return false;
	}

	void RestoreStowedMode()
	{
		if ( !_stowedMode.IsValid() ) return;

		// A tool picked from the menu meanwhile wins
		if ( GetCurrentMode() is null )
			_stowedMode.Enabled = true;

		_stowedMode = null;
	}

	/// <summary>
	/// Called every frame in place of the tool gun's control while a VR menu has the trigger, see <see cref="ToolMode.OnVRMenuPause"/>.
	/// </summary>
	internal void PauseForVRMenu() => GetCurrentMode()?.OnVRMenuPause();

	/// <inheritdoc />
	protected override void OnHolstered()
	{
		base.OnHolstered();

		// Switched away or dropped while in the pouch - don't leave the gun without a mode
		RestoreStowedMode();
	}
}
