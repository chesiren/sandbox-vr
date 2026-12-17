using Sandbox.UI;

/// <summary>
/// The chat on the wrist, on <see cref="VRWatchChat"/> just above the back of the watch. The platform's own chat overlay is only on the
/// monitor, so this shows what it reports through <see cref="IChatEvent"/> and sends with <see cref="Sandbox.Platform.Chat.Say"/>.
/// The last messages show just above the watch's buttons for a few seconds, opening it shows the whole history and a text entry
/// that <see cref="VRKeyboard"/> types into.
/// </summary>
public sealed class VRChat : PanelComponent, IChatEvent
{
	/// <summary>
	/// Colour of the platform's "player joined" notice.
	/// </summary>
	public static readonly Color JoinedColor = new( 0.66f, 0.875f, 0f );

	/// <summary>
	/// Colour of the platform's "player left" notice.
	/// </summary>
	public static readonly Color LeftColor = new( 1f, 0.42f, 0.24f );

	const int MaxEntries = 100;

	// The platform words these itself, in English, behind a wave
	const string JoinedSuffix = " has joined the game";
	const string LeftSuffix = " left the game";
	const string Wave = "👋";

	/// <summary>
	/// Is the history and its text entry up?
	/// </summary>
	public static bool IsOpen { get; private set; }

	Panel _box;
	Panel _history;
	Panel _recentList;
	ChatTextEntry _entry;

	protected override void OnEnabled()
	{
		base.OnEnabled();

		if ( Panel is null || _box.IsValid() ) return;

		var recent = Panel.Add.Panel( "recent" );
		_recentList = recent.Add.Panel( "recent-list" );

		_box = Panel.Add.Panel( "box" );
		// Brings the keyboard back if it was closed some other way while the chat stayed open
		_box.AddEventListener( "onclick", () => { if ( IsOpen ) _entry.Focus(); } );
		_history = _box.Add.Panel( "history" );
		_history.PreferScrollToBottom = true;

		_entry = _box.AddChild<ChatTextEntry>( "entry" );
		_entry.MaxLength = Sandbox.Platform.Chat.MaxMessageLength;
		_entry.Placeholder = "#vr.chat.placeholder";
		_entry.AddEventListener( "onsubmit", Submit );
		_entry.AddEventListener( "oncancel", Close );
	}

	protected override void OnDisabled()
	{
		base.OnDisabled();

		if ( IsOpen ) Close();
	}

	void IChatEvent.OnChatMessage( ChatMessageEvent e )
	{
		if ( !_history.IsValid() ) return;

		var line = Line.From( e );
		_history.AddChild( line );
		_recentList.AddChild( line.Copy( fades: true ) );

		while ( _history.ChildrenCount > MaxEntries )
			_history.GetChild( 0 ).Delete( true );
	}

	protected override void OnUpdate()
	{
		if ( Panel is null ) return;

		var enabled = Sandbox.Platform.Chat.Enabled;
		Panel.Style.Display = enabled ? DisplayMode.Flex : DisplayMode.None;

		if ( !enabled && IsOpen ) Close();
	}

	/// <summary>
	/// Opens the history and focuses the text entry, which brings up <see cref="VRKeyboard"/>.
	/// </summary>
	public void Open()
	{
		if ( !_entry.IsValid() ) return;

		IsOpen = true;
		_entry.Text = "";
		_entry.Focus();
		SetClass( "open", true );
	}

	/// <summary>
	/// Closes the history without sending what was typed.
	/// </summary>
	public void Close()
	{
		IsOpen = false;
		SetClass( "open", false );

		if ( !_entry.IsValid() ) return;

		_entry.Blur();
		_entry.Text = "";
	}

	void Submit()
	{
		if ( !IsOpen ) return;

		var text = _entry.Text?.Trim();
		if ( !string.IsNullOrEmpty( text ) )
			Sandbox.Platform.Chat.Say( text );

		Close();
	}

	/// <summary>
	/// One message, in the history, or in the recent messages where it fades out on its own.
	/// </summary>
	sealed class Line : Panel
	{
		const float VisibleTime = 8f;
		const float FadeTime = 0.6f;

		readonly string _name;
		readonly string _text;
		readonly long _steamId;
		readonly Color? _color;
		readonly bool _fades;
		readonly RealTimeSince _age;

		Line( string name, string text, long steamId, Color? color, bool fades, RealTimeSince age )
		{
			_name = name;
			_text = text;
			_steamId = steamId;
			_color = color;
			_fades = fades;
			_age = age;

			AddClass( "line" );

			if ( name is null )
			{
				AddClass( "system" );
			}
			else
			{
				if ( steamId != 0 ) AddChild( new Image { Classes = "avatar", Texture = Texture.LoadAvatar( steamId ) } );
				else Add.Panel( "avatar" );

				AddChild( new Label { Tokenize = false, Text = $"{name}:", Classes = "name" } );
			}

			// Not tokenized, so a message starting with # can't pull a phrase out of the localization files
			var label = AddChild( new Label { Tokenize = false, Text = text, Classes = "text" } );
			if ( color is { } c ) label.Style.FontColor = c;
		}

		public static Line From( ChatMessageEvent e )
		{
			var message = e.Message ?? "";

			if ( e.Sender is { } sender )
				return new Line( sender.DisplayName, message, (long)sender.SteamId, null, false, 0 );

			Color? color = message.EndsWith( JoinedSuffix ) ? JoinedColor : message.EndsWith( LeftSuffix ) ? LeftColor : null;
			if ( color is not null && message.StartsWith( Wave ) )
				message = message[Wave.Length..].Trim();

			return new Line( null, message, 0, color, false, 0 );
		}

		public Line Copy( bool fades ) => new( _name, _text, _steamId, _color, fades, _age );

		public override void Tick()
		{
			base.Tick();

			if ( !_fades ) return;

			var alpha = 1f - MathX.Clamp( (_age - VisibleTime) / FadeTime, 0f, 1f );
			Style.Opacity = alpha;

			if ( alpha <= 0f ) Delete();
		}
	}

	/// <summary>
	/// A single line text entry that sends on enter.
	/// </summary>
	sealed class ChatTextEntry : TextEntry
	{
		public ChatTextEntry()
		{
			Multiline = true;
		}

		public override bool CanEnterCharacter( char c )
		{
			return c != '\n' && c != '\r' && base.CanEnterCharacter( c );
		}

		public override void OnButtonTyped( ButtonEvent e )
		{
			if ( e.Button is "enter" or "pad_enter" )
			{
				e.StopPropagation = true;
				Blur();
				CreateEvent( "onsubmit", Text );
				return;
			}

			base.OnButtonTyped( e );
		}
	}
}
