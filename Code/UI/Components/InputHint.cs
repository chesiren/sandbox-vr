using Sandbox.UI;

namespace Sandbox;

/// <summary>
/// Displays the current device glyph for an action or the keyboard glyph for a physical binding.
/// </summary>
public class InputHint : Panel
{
	/// <summary>
	/// The action whose binding to display.
	/// </summary>
	[Parameter] public string Action { get; set; }

	/// <summary>
	/// The physical key to display for a binding captured without an action.
	/// </summary>
	[Parameter] public string Key { get; set; }

	/// <summary>
	/// The requested resolution of the glyph texture.
	/// </summary>
	[Parameter] public InputGlyphSize GlyphSize { get; set; } = InputGlyphSize.Medium;

	// Resolving a glyph builds strings and a lookup every call. It only changes with a rebind or a switch between
	// keyboard and controller, so look again on those or twice a second.
	(string Action, string Key, InputGlyphSize Size, bool Controller) _resolvedFor;
	RealTimeSince _sinceResolved;

	/// <inheritdoc/>
	public override void Tick()
	{
		if ( VRMode.IsActive && VRInputNames.Button( Action ) is { } button )
		{
			ShowButton( button );
			return;
		}

		var inputs = (Action, Key, GlyphSize, Input.UsingController);
		if ( inputs == _resolvedFor && _sinceResolved < 0.5f ) return;
		_resolvedFor = inputs;
		_sinceResolved = 0;

		var glyph = string.IsNullOrWhiteSpace( Action ) ? null : Input.GetGlyph( Action, GlyphSize, false );
		if ( Key is not null ) glyph = Input.Keyboard.GetGlyph( Key, GlyphSize, false );
		if ( glyph == Style.BackgroundImage ) return;

		Style.BackgroundImage = glyph;
		Style.AspectRatio = glyph.IsValid() ? (float)glyph.Width / glyph.Height : null;
	}

	Label _buttonLabel;

	/// <summary>
	/// In VR, the button's name on a key cap. The glyphs are for what's bound to the action, which the controllers aren't.
	/// </summary>
	void ShowButton( string button )
	{
		if ( !_buttonLabel.IsValid() )
		{
			Style.SetBackgroundImage( string.Empty );
			Style.BackgroundColor = Color.White.WithAlpha( 0.92f );
			Style.BorderTopLeftRadius = Style.BorderTopRightRadius = Style.BorderBottomLeftRadius = Style.BorderBottomRightRadius = Length.Pixels( 2 );
			Style.PaddingLeft = Style.PaddingRight = Length.Pixels( 8 );
			Style.AlignItems = Align.Center;
			Style.JustifyContent = Justify.Center;
			Style.FontColor = new Color( 0.07f, 0.07f, 0.07f );

			_buttonLabel = AddChild<Label>();
		}

		_buttonLabel.Text = button;
	}
}
