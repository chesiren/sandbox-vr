/// <summary>
/// Rounds held together to load a gun in one go, like a revolver's speedloader or a shotgun's speed strip. Pushed into
/// an open cylinder or a tube's loading port, it gives up as many rounds as fit and stays in the hand. Push loose rounds
/// into it to fill it back up. Kept by whoever holds it.
/// </summary>
public sealed class AmmoClip : RoundStore
{
	[RequireComponent] public GunplayInteractable Interactable { get; set; }

	/// <summary>
	/// The rounds shown on the model, the first one out first. Those past <see cref="RoundStore.BulletCount"/> are hidden.
	/// They can be the model's bones.
	/// </summary>
	[Property] public List<GameObject> Rounds { get; set; } = new();

	Transform[] _rest;
	Transform[] _restOnModel;

	protected override void OnLoadedByHand()
	{
		VRMode.Pulse( Interactable?.PrimaryGrabPoint?.Hand?.Controller, 0.2f, 0.2f );
	}

	/// <summary>
	/// Is <paramref name="go"/> one of the rounds, or part of one?
	/// </summary>
	bool IsInRound( GameObject go )
	{
		for ( var current = go; current.IsValid() && current != GameObject; current = current.Parent )
		{
			if ( Rounds.Contains( current ) ) return true;
		}

		return false;
	}

	protected override void OnPreRender()
	{
		if ( Rounds is null || Rounds.Count == 0 ) return;

		// The model whose bones the rounds can be, like the speedloader's. Not a round's own model, like a speed strip's
		// shells, which are objects of their own
		var renderer = GetComponentsInChildren<SkinnedModelRenderer>( true ).FirstOrDefault( r => !IsInRound( r.GameObject ) );

		if ( _rest is null || _rest.Length != Rounds.Count )
		{
			_rest = Rounds.Select( r => r.IsValid() ? r.LocalTransform : default ).ToArray();

			// A round that's a bone is placed relative to the model, where the prefab lays it: straight under the model,
			// clear of the shrunk gun bones it really hangs off
			_restOnModel =Rounds.Select( r => r.IsValid() && renderer.IsValid() ? renderer.WorldTransform.ToLocal( r.WorldTransform ) : default ).ToArray();
		}

		var shown = Rounds.Count - BulletCount;
		for ( var i = 0; i < Rounds.Count; i++ )
		{
			if ( !Rounds[i].IsValid() ) continue;

			// Asked every frame: the model's bones aren't there yet on the first one
			var scale = i >= shown ? 1f : 0.001f;
			if ( !renderer.IsValid() || !renderer.GetBoneObject( Rounds[i].Name ).IsValid() )
			{
				Rounds[i].LocalTransform = _rest[i].WithScale( _rest[i].Scale * scale );
				continue;
			}

			// The rest pose's skeleton makes the model's bones again in their real places, leaving the ones in the list
			// behind: moving those showed nothing
			if ( renderer.GetBoneObject( Rounds[i].Name ) is { } live && live.IsValid() && live != Rounds[i] )
				Rounds[i] = live;

			// Bones go back to the animation every frame unless we own them
			Rounds[i].Flags |= GameObjectFlags.ProceduralBone;
			Rounds[i].WorldTransform = renderer.WorldTransform.ToWorld( _restOnModel[i].WithScale( _restOnModel[i].Scale * scale ) );
		}
	}
}
