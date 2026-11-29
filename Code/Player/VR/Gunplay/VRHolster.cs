using Sandbox.VR;

/// <summary>
/// What a <see cref="VRHolster"/> takes.
/// </summary>
public enum HolsterKind
{
	/// <summary>
	/// One gun, grenade, camera or crowbar.
	/// </summary>
	Weapon,

	/// <summary>
	/// Any number of magazines, clips and loose rounds.
	/// </summary>
	Ammo
}

/// <summary>
/// A bubble on the local VR player's hip that keeps the gunplay objects let go of inside it, and gives them back to a
/// hand that takes hold of them. Ported from gunbuilder's player pouches. Only on the local player's machine: what it
/// keeps is networked, so everyone sees it at the hip, and nobody else can take it, see
/// <see cref="BaseGunplayInteractable.Holstered"/>.
/// </summary>
public sealed class VRHolster : Component, IGrabbable.IGrabListener
{
	public HolsterKind Kind { get; set; }

	public VRPlayer Owner { get; set; }

	public ModelRenderer Renderer { get; set; }

	/// <summary>
	/// How close the hand has to be to the bubble's middle when it lets go, in world units.
	/// </summary>
	public float Radius { get; set; } = 8f;

	/// <summary>
	/// How long something let go of takes to slide into place, in seconds.
	/// </summary>
	const float SettleTime = 0.15f;

	readonly List<Stored> _stored = new();

	sealed class Stored
	{
		public BaseGunplayInteractable Interactable;
		public TimeSince TimeSinceStored;
	}

	/// <summary>
	/// What this keeps, in the order it went in.
	/// </summary>
	public IEnumerable<BaseGunplayInteractable> Contents => _stored.Select( x => x.Interactable );

	/// <summary>
	/// Does a holster on this machine keep <paramref name="interactable"/>?
	/// </summary>
	public static bool Claims( BaseGunplayInteractable interactable )
	{
		var scene = interactable.Scene;
		return scene is not null && scene.GetAllComponents<VRHolster>().Any( x => x._stored.Any( s => s.Interactable == interactable ) );
	}

	static bool IsAmmo( BaseGunplayInteractable interactable ) =>
		interactable.GetComponent<GunMagazine>().IsValid() || interactable.GetComponent<AmmoClip>().IsValid() || interactable.GetComponent<LooseRound>().IsValid();

	/// <summary>
	/// Would this take <paramref name="interactable"/>, with room for it? Never a slide or a pin, only whole objects.
	/// </summary>
	public bool Accepts( BaseGunplayInteractable interactable )
	{
		if ( interactable is not GunplayInteractable ) return false;

		// Its fuse starts when it's let go
		if ( interactable is PhysicalGrenade { PinPulled: true } ) return false;

		return Kind switch
		{
			HolsterKind.Ammo => IsAmmo( interactable ),
			_ => !IsAmmo( interactable ) && _stored.Count == 0,
		};
	}

	void IGrabbable.IGrabListener.OnGrabStart( BaseGunplayInteractable interactable, GunplayHand hand )
	{
		var stored = _stored.FirstOrDefault( x => x.Interactable == interactable );
		if ( stored is null ) return;

		_stored.Remove( stored );
		interactable.SetHolstered( false );
	}

	void IGrabbable.IGrabListener.OnGrabEnd( BaseGunplayInteractable interactable, GunplayHand hand )
	{
		if ( !interactable.IsValid() || !hand.IsValid() || hand.Owner != Owner ) return;

		// Still in the other hand, or let go of because it went into a gun or someone else took it
		if ( interactable.IsHeld || interactable.IsProxy ) return;
		if ( interactable.GetComponent<Attachable>() is { IsAttached: true } ) return;

		if ( !Accepts( interactable ) ) return;
		if ( hand.WorldPosition.Distance( WorldPosition ) > Radius ) return;

		// Already let go of into another bubble that overlaps this one
		if ( Claims( interactable ) ) return;

		_stored.Add( new Stored { Interactable = interactable, TimeSinceStored = 0 } );
		interactable.FreezeMotion();
		interactable.SetHolstered( true );

		if ( hand.Controller is { } controller )
			VRMode.Pulse( controller, 0.3f, 0.05f );
	}

	/// <summary>
	/// Holds what this keeps on the bubble, and shows the bubble while there's something to put in it. Called by
	/// <see cref="VRPlayer"/> once it has moved the bubble with the body, every frame.
	/// </summary>
	public void Follow()
	{
		// Gone, or taken over by someone else (the host, if we lost the connection to it)
		_stored.RemoveAll( x => !x.Interactable.IsValid() || x.Interactable.IsProxy );

		foreach ( var stored in _stored )
		{
			if ( stored.Interactable.IsHeld ) continue;

			var target = HoldTransform( stored.Interactable );
			var interactable = stored.Interactable;

			if ( stored.TimeSinceStored < SettleTime )
			{
				var t = (Time.Delta / MathF.Max( SettleTime - stored.TimeSinceStored, Time.Delta )).Clamp( 0f, 1f );
				interactable.WorldPosition = interactable.WorldPosition.LerpTo( target.Position, t );
				interactable.WorldRotation = Rotation.Lerp( interactable.WorldRotation, target.Rotation, t );
			}
			else
			{
				interactable.WorldPosition = target.Position;
				interactable.WorldRotation = target.Rotation;
			}
		}

		UpdateBubble();
	}

	/// <summary>
	/// Where <paramref name="interactable"/> goes: turned like the bubble, with its main grab point in the middle, so
	/// the hand finds it there.
	/// </summary>
	Transform HoldTransform( BaseGunplayInteractable interactable )
	{
		var rotation = WorldRotation;
		var grip = interactable.PrimaryGrabPoint?.GameObject;
		var offset = grip.IsValid() ? interactable.WorldRotation.Inverse * (grip.WorldPosition - interactable.WorldPosition) : Vector3.Zero;

		return new Transform( WorldPosition - rotation * offset, rotation );
	}

	void UpdateBubble()
	{
		if ( !Renderer.IsValid() ) return;

		var hands = new[] { Owner?.DominantGunplayHand, Owner?.OffGunplayHand };
		var offering = hands.Where( x => x.IsValid() && x.IsHolding() && x.CurrentGrabbable.Interactable is { } held && Accepts( held ) ).ToList();

		Renderer.Enabled = _stored.Count > 0 || offering.Count > 0;

		// Brighter with a hand close enough to put it in
		var inRange = offering.Any( x => x.WorldPosition.Distance( WorldPosition ) <= Radius );
		Renderer.Tint = Color.White.WithAlpha( inRange ? 1f : 0.45f );
	}
}
