using Sandbox.UI;

/// <summary>
/// The other side of the watch, seen with the palm turned up: the buttons for what has no button on the controllers, and the
/// screen HUD's kill feed and voices, moved here by <see cref="VRHud"/> so they're there when wanted and out of the way
/// otherwise, with the chat just above it on <see cref="VRWatchChat"/>. The laser clicks the buttons, so it only takes the
/// laser while it's facing the player.
/// </summary>
public sealed class VRWatchBack : VRHudPanel
{
	/// <summary>
	/// How wide the panel is, in world units.
	/// </summary>
	[Property] public float Width { get; set; } = 14f;

	/// <summary>
	/// How far off the inside of the wrist the panel floats, in world units.
	/// </summary>
	[Property] public float FaceHeight { get; set; } = 1.5f;

	protected override Vector2 PanelPixels => new( 1000, 800 );

	float _visibility;

	protected override float Visibility => _visibility;

	protected override void OnEnabled()
	{
		base.OnEnabled();

		if ( Panel is null ) return;

		if ( Panel.ChildrenCount > 0 ) return;

		AddButton( "vr.watch.scores", () => VRHud.ScoreboardOpen = !VRHud.ScoreboardOpen );
		_mic = AddButton( "vr.watch.mic", () => VRPlayer.MicMuted = !VRPlayer.MicMuted );
		_micState = _mic.AddChild<Label>( "state" );
		_chat = AddButton( "vr.watch.chat", ToggleChat );
	}

	Panel _mic;
	Label _micState;
	Panel _chat;

	void ToggleChat()
	{
		if ( Scene.Get<VRChat>() is not { } chat ) return;

		// The keyboard puts the focus back on its text entry, so it has to let go first
		if ( !VRChat.IsOpen ) chat.Open();
		else if ( VRKeyboard.IsOpen ) Scene.Get<VRKeyboard>().Cancel();
		else chat.Close();
	}

	protected override void OnUpdate()
	{
		if ( _chat.IsValid() )
			_chat.Style.Display = Sandbox.Platform.Chat.Enabled ? DisplayMode.Flex : DisplayMode.None;

		if ( !_mic.IsValid() ) return;

		_mic.SetClass( "off", VRPlayer.MicMuted );
		_micState.Text = Game.Language.GetPhrase( VRPlayer.MicMuted ? "vr.toggle.off" : "vr.toggle.on" );
	}

	Panel AddButton( string phrase, Action action )
	{
		var button = Panel.Add.Panel( "button" );
		button.AddChild( new Label { Text = Game.Language.GetPhrase( phrase ) } );
		button.AddEventListener( "onclick", action );
		return button;
	}

	/// <summary>
	/// How visible the panel is right now, 0 to 1, for <see cref="VRWatchChat"/> to match.
	/// </summary>
	internal float Shown => _visibility;

	/// <summary>
	/// How tall the panel is drawn, in world units. From the engine's own pixel size, which is half the one
	/// <see cref="VRHudPanel"/> sizes panels with.
	/// </summary>
	internal float Height => PanelPixels.y * WorldScale.x * Sandbox.UI.WorldPanel.ScreenToWorldScale;

	/// <summary>
	/// Where the panel sits this frame, off the inside of the wrist, facing out of it.
	/// </summary>
	internal Transform FacePose()
	{
		var hand = VRWatch.Hand.AimTransform;
		var face = -VRWatch.FaceDirection( hand );
		var watch = Scene.Get<VRWatch>();
		var position = hand.Position - hand.Rotation.Forward * (watch?.WristDistance ?? 5f) + face * FaceHeight;

		return new Transform( position, Rotation.LookAt( face, hand.Rotation.Up ) );
	}

	protected override void Place( Transform head )
	{
		var pose = FacePose();
		var position = pose.Position;
		var face = pose.Rotation.Forward;

		PlaceAt( position, pose.Rotation, Width );

		var toHead = (head.Position - position).Normal;
		var lookedAt = Vector3.Dot( face, toHead ) > 0.4f;
		_visibility = _visibility.Approach( lookedAt ? 1f : 0f, Time.Delta * 8f );

		InteractionRange = lookedAt ? 2000f : 0f;
	}
}
