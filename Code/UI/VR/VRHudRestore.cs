using System.Text.Json.Nodes;

/// <summary>
/// Gives a client its HUD back when the host's snapshot left it out. A VR host keeps its HUD out of snapshots once
/// <see cref="VRHud"/> has moved it into the world, so a client loads the HUD from the system scene instead. The objects
/// keep the scene file's ids, so the host's RPCs on them still land, like the kill feed's.
/// </summary>
public sealed class VRHudRestore : GameObjectSystem
{
	/// <summary>
	/// The project's system scene, as set in sandbox.sbproj.
	/// </summary>
	const string SystemScene = "scenes/system.scene";

	bool _done;

	public VRHudRestore( Scene scene ) : base( scene )
	{
		Listen( Stage.StartUpdate, -100, Update, "VRHudRestore" );
	}

	void Update()
	{
		if ( _done || Scene.IsLoading ) return;

		_done = true;
		Restore( Scene );
	}

	/// <summary>
	/// Loads the HUD from the system scene if this client has none. Does nothing on the host or outside a game.
	/// </summary>
	public static void Restore( Scene scene )
	{
		if ( !scene.IsValid() || scene.IsEditor || !Networking.IsClient ) return;
		if ( scene.GetAllComponents<HudLayer>().Any() ) return;

		var file = ResourceLibrary.Get<SceneFile>( SystemScene );
		var node = file?.GameObjects?.FirstOrDefault( IsHud );
		if ( node is null ) return;

		using var _ = scene.Push();

		var hud = new GameObject( false );
		hud.Deserialize( node.DeepClone().AsObject() );
	}

	static bool IsHud( JsonObject node )
	{
		return node["Components"] is JsonArray components
			&& components.Any( x => x?["__type"]?.GetValue<string>() == "Sandbox.HudLayer" );
	}
}
