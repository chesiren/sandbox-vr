/// <summary>
/// Weapons the sandbox didn't write, such as a mounted game's. They're plain engine <see cref="BaseCombatWeapon"/>s, so
/// none of the VR handling in <see cref="BaseSandboxWeapon"/> reaches them: see <c>VRPlayer.ForeignWeapons.cs</c> for
/// what the VR player does for them instead.
/// </summary>
public static class ForeignWeapons
{
	/// <summary>
	/// Is this an engine weapon the sandbox didn't write, such as a mounted game's?
	/// </summary>
	public static bool IsForeign( this BaseCombatWeapon weapon ) => weapon.IsValid() && weapon is not BaseSandboxWeapon;
}
