using Sandbox.UI;

namespace Sandbox;

/// <summary>
/// The tools menu's theme and pin buttons, copied onto the spawn tabs' bar in VR. Only one half of the spawn menu shows
/// there at a time, so the tools menu's own buttons are out of reach on the spawn tabs.
/// </summary>
internal static class VRMenuButtons
{
	/// <summary>
	/// Adds the buttons to the end of the bar, once.
	/// </summary>
	public static void AddTo( TabBar bar )
	{
		if ( !VRMode.IsActive || !bar.IsValid() || bar.Children.OfType<ThemeButton>().Any() ) return;

		bar.AddChild( new ThemeButton() );
		bar.AddChild( new PinButton() );
	}

	sealed class ThemeButton : Button
	{
		InterfaceTheme? _theme;

		public ThemeButton() : base( null, ToggleTheme )
		{
			AddClass( "theme-toggle" );
		}

		static void ToggleTheme() => GamePreferences.SetTheme( GamePreferences.Theme == InterfaceTheme.Dark ? InterfaceTheme.Light : InterfaceTheme.Dark );

		public override void Tick()
		{
			base.Tick();

			if ( _theme == GamePreferences.Theme ) return;

			_theme = GamePreferences.Theme;
			var isDark = _theme == InterfaceTheme.Dark;
			Icon = isDark ? "light_mode" : "dark_mode";
			Tooltip = isDark ? "#spawnmenu.utility.theme.switch_light" : "#spawnmenu.utility.theme.switch_dark";
		}
	}

	sealed class PinButton : Button
	{
		public PinButton() : base( null, "push_pin", () => Game.ActiveScene?.Get<SpawnMenuHost>()?.TogglePin() )
		{
		}

		public override void Tick()
		{
			base.Tick();

			var pinned = Game.ActiveScene?.Get<SpawnMenuHost>()?.IsPinned == true;
			SetClass( "selected", pinned );
			Tooltip = pinned ? "#spawnmenu.common.unpin" : "#spawnmenu.common.pin";
		}
	}
}
