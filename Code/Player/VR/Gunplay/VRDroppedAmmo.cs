/// <summary>
/// Clears away magazines, clips and rounds dropped on the floor after they've been lying there a while: the ones handed
/// out by the ammo pouch, or that came in a gun. One a hand takes back off the floor is kept for good, it's being
/// reloaded by hand. Host only.
/// </summary>
public sealed class VRDroppedAmmo : GameObjectSystem<VRDroppedAmmo>
{
	/// <summary>
	/// Marks ammo that goes once it's been dropped for <see cref="Lifetime"/>.
	/// </summary>
	public const string Tag = "pouch_ammo";

	/// <summary>
	/// How long dropped ammo stays, in seconds.
	/// </summary>
	public const float Lifetime = 120f;

	readonly Dictionary<GameObject, TimeSince> _dropped = new();
	readonly HashSet<GameObject> _kept = new();
	TimeSince _sinceCheck;

	public VRDroppedAmmo( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishUpdate, 0, Check, "VRDroppedAmmo" );
	}

	void Check()
	{
		if ( !Game.IsPlaying || (Networking.IsActive && !Networking.IsHost) ) return;
		if ( _sinceCheck < 1f ) return;
		_sinceCheck = 0;

		var seen = new HashSet<GameObject>();
		foreach ( var interactable in Scene.GetAllComponents<BaseGunplayInteractable>() )
		{
			var root = interactable.GameObject.Root;
			if ( !root.Tags.Has( Tag ) || _kept.Contains( root ) || !seen.Add( root ) ) continue;

			var inUse = interactable.HeldByOwner || interactable.Holstered || interactable.GetComponent<Attachable>() is { IsAttached: true };
			if ( inUse )
			{
				// Picked back up off the floor: kept
				if ( _dropped.Remove( root ) ) _kept.Add( root );
				continue;
			}

			if ( !_dropped.TryGetValue( root, out var since ) )
			{
				_dropped[root] = 0;
				continue;
			}

			if ( since > Lifetime )
			{
				_dropped.Remove( root );
				root.Destroy();
			}
		}

		// Gone some other way
		foreach ( var gone in _dropped.Keys.Where( x => !x.IsValid() || !seen.Contains( x ) ).ToList() )
			_dropped.Remove( gone );

		_kept.RemoveWhere( x => !x.IsValid() );
	}
}
