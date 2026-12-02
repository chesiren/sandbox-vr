/// <summary>
/// Feeds the stat behind the secret_phrase achievement, counted only for the player who said it.
/// </summary>
internal sealed class ChatStats : GameObjectSystem<ChatStats>, IChatEvent
{
	const string SecretPhrase = "colmore";

	public ChatStats( Scene scene ) : base( scene )
	{
	}

	void IChatEvent.OnChatMessage( ChatMessageEvent e )
	{
		if ( e.Sender is not { } sender || sender.SteamId != Connection.Local?.SteamId )
			return;

		if ( !(e.Message ?? "").Contains( SecretPhrase, StringComparison.OrdinalIgnoreCase ) )
			return;

		Sandbox.Services.Stats.Increment( "secret_phrase", 1 );
	}
}
