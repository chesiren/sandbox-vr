using Sandbox.VR;

/// <summary>
/// What a <see cref="VRHolster"/> is for.
/// </summary>
public enum HolsterKind
{
	/// <summary>
	/// The physical weapon that's out of the inventory, on the dominant hip.
	/// </summary>
	Weapon,

	/// <summary>
	/// The second physical gun, on the other hip.
	/// </summary>
	Secondary,

	/// <summary>
	/// A magazine, clip or round for the gun in hand, from the inventory's reserve.
	/// </summary>
	Ammo,

	/// <summary>
	/// A grenade of the chosen type, from the inventory's reserve.
	/// </summary>
	Grenade
}

/// <summary>
/// A bubble on the local VR player's body that keeps one gunplay object and gives it back to a hand that takes hold
/// of it. Ported from gunbuilder's player pouches. <see cref="VRPlayer"/> decides what goes in each: the weapons out of
/// the inventory, or ammo and grenades handed out from the reserve, which go back into it when let go of inside.
/// <para>Only on the local player's machine. What it keeps is networked, so everyone sees it on the body, and nobody else
/// can take it, see <see cref="BaseGunplayInteractable.Holstered"/>.</para>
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
	/// The bubble shows even when empty and with nothing in hand for it, like the ammo pouch while a gun's out.
	/// </summary>
	public bool AlwaysShown { get; set; }

	/// <summary>
	/// How long something let go of takes to slide into place, in seconds.
	/// </summary>
	const float SettleTime = 0.15f;

	TimeSince _timeSinceStored;
	TextRenderer _label;
	string _labelText;

	/// <summary>
	/// What this keeps, if anything.
	/// </summary>
	public BaseGunplayInteractable Stored { get; private set; }

	/// <summary>
	/// Does a holster on this machine keep <paramref name="interactable"/>?
	/// </summary>
	public static bool Claims( BaseGunplayInteractable interactable )
	{
		var scene = interactable.Scene;
		return scene is not null && scene.GetAllComponents<VRHolster>().Any( x => x.Stored == interactable );
	}

	/// <summary>
	/// Is <paramref name="interactable"/> a weapon, held by its grip in toggle mode and kept in a weapon pouch: a gun,
	/// the crowbar or the camera. Grenades aren't, they're thrown by letting go.
	/// </summary>
	public static bool IsWeapon( BaseGunplayInteractable interactable ) =>
		interactable is PhysicalGun or PhysicalCamera || (interactable is GunplayInteractable && interactable.GetComponentInChildren<MeleeImpact>( true ).IsValid());

	/// <summary>
	/// Is <paramref name="interactable"/> a magazine, a clip or a loose round?
	/// </summary>
	public static bool IsAmmo( BaseGunplayInteractable interactable ) =>
		interactable.GetComponent<GunMagazine>().IsValid() || interactable.GetComponent<AmmoClip>().IsValid() || interactable.GetComponent<LooseRound>().IsValid();

	/// <summary>
	/// Would this take <paramref name="interactable"/>, with room for it?
	/// </summary>
	public bool Accepts( BaseGunplayInteractable interactable ) =>
		!Stored.IsValid() && interactable is GunplayInteractable && Owner.IsValid() && Owner.PouchAccepts( Kind, interactable );

	/// <summary>
	/// Would letting go of <paramref name="interactable"/> here put it in, or back into the reserve?
	/// </summary>
	public bool TakesBack( BaseGunplayInteractable interactable ) => Owner.IsValid() && Owner.PouchTakesBack( Kind, interactable );

	void IGrabbable.IGrabListener.OnGrabStart( BaseGunplayInteractable interactable, GunplayHand hand )
	{
		if ( interactable != Stored ) return;

		Stored = null;
		interactable.SetHolstered( false );
		Owner?.OnTakenFromPouch( Kind, interactable );
	}

	void IGrabbable.IGrabListener.OnGrabEnd( BaseGunplayInteractable interactable, GunplayHand hand )
	{
		if ( !interactable.IsValid() || !hand.IsValid() || hand.Owner != Owner ) return;
		if ( hand.WorldPosition.Distance( WorldPosition ) > Radius ) return;

		// Still in the other hand, or let go of because it went into a gun
		if ( interactable.IsHeld || interactable.IsProxy ) return;
		if ( interactable.GetComponent<Attachable>() is { IsAttached: true } ) return;

		var kept = TakesBack( interactable ) ? Owner.ReturnToReserve( interactable ) : TryStore( interactable );
		if ( kept && hand.Controller is { } controller )
			VRMode.Pulse( controller, 0.3f, 0.05f );
	}

	/// <summary>
	/// Keeps <paramref name="interactable"/> if it fits and nothing holds it any more.
	/// </summary>
	public bool TryStore( BaseGunplayInteractable interactable )
	{
		if ( !interactable.IsValid() ) return false;

		// Still in a hand, or someone else took it
		if ( interactable.IsHeld || interactable.IsProxy ) return false;
		if ( interactable.GetComponent<Attachable>() is { IsAttached: true } ) return false;

		if ( !Accepts( interactable ) ) return false;

		// Already in another bubble that overlaps this one
		if ( Claims( interactable ) ) return false;

		Stored = interactable;
		_timeSinceStored = 0;
		interactable.FreezeMotion();
		interactable.SetHolstered( true );
		return true;
	}

	/// <summary>
	/// Stops keeping what's in it, without letting it fall: it's on its way back into the reserve.
	/// </summary>
	public void Clear() => Stored = null;

	/// <summary>
	/// Text over the bubble, like how many magazines are left. Null for none.
	/// </summary>
	public void SetLabel( string text )
	{
		if ( text == _labelText ) return;
		_labelText = text;

		if ( string.IsNullOrEmpty( text ) )
		{
			_label?.GameObject.Destroy();
			_label = null;
			return;
		}

		if ( !_label.IsValid() )
		{
			var go = new GameObject( GameObject, true, "Label" );
			go.Flags |= GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
			_label = go.AddComponent<TextRenderer>();
			_label.Billboard = TextRenderer.BillboardMode.Always;
		}

		_label.TextScope = new TextRendering.Scope( text, Color.White, 32 )
		{
			Shadow = new TextRendering.Shadow { Color = Color.Black, Enabled = true, Offset = 2, Size = 4 }
		};
	}

	/// <summary>
	/// Holds what this keeps on the bubble, and shows the bubble while it's of use. Called by <see cref="VRPlayer"/>
	/// once it has moved the bubble with the body, every frame.
	/// </summary>
	public void Follow()
	{
		// Gone, or taken over by someone else (the host, if we lost the connection to it)
		if ( Stored is not null && (!Stored.IsValid() || Stored.IsProxy) )
			Stored = null;

		// A weapon that swapped hips: let go here, it's put in the other pouch next
		if ( Stored.IsValid() && Kind is HolsterKind.Weapon or HolsterKind.Secondary && !Owner.PouchAccepts( Kind, Stored ) )
		{
			Stored.SetHolstered( false );
			Stored = null;
		}

		if ( Stored.IsValid() && !Stored.IsHeld )
		{
			var target = HoldTransform( Stored );

			if ( _timeSinceStored < SettleTime )
			{
				var t = (Time.Delta / MathF.Max( SettleTime - _timeSinceStored, Time.Delta )).Clamp( 0f, 1f );
				Stored.WorldPosition = Stored.WorldPosition.LerpTo( target.Position, t );
				Stored.WorldRotation = Rotation.Lerp( Stored.WorldRotation, target.Rotation, t );
			}
			else
			{
				Stored.WorldTransform = target.WithScale( Stored.WorldScale );
			}
		}

		if ( _label.IsValid() )
		{
			// Above the bubble, kept small: it's read at arm's length
			_label.WorldPosition = WorldPosition + Vector3.Up * Radius * 0.8f;
			_label.WorldScale = 0.05f;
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
		var offering = hands.Where( x => x.IsValid() && x.IsHolding() && x.CurrentGrabbable.Interactable is { } held && (Accepts( held ) || TakesBack( held )) ).ToList();

		Renderer.Enabled = Stored.IsValid() || offering.Count > 0 || AlwaysShown;

		// Brighter with a hand close enough to put it in, or to take what's in it
		var reaching = Stored.IsValid() ? hands.Where( x => x.IsValid() && !x.IsHolding() ) : offering;
		var inRange = reaching.Any( x => x.WorldPosition.Distance( WorldPosition ) <= Radius );
		Renderer.Tint = Color.White.WithAlpha( inRange ? 1f : 0.45f );
	}
}
