/// <summary>
/// A gun held and worked by VR hands: a magazine goes in its <see cref="AttachmentPoint"/>, the slide feeds the
/// <see cref="GunChamber"/>, and the trigger of the hand on its grip fires. Ported from gunbuilder's Weapon.
/// <para>The holder's machine owns the gun and decides every shot. The shot is sent to everyone for its effects, the
/// holder's machine says what its bullets hit, and the host deals the damage, as the player who fired.</para>
/// </summary>
public sealed class PhysicalGun : GunplayInteractable
{
	/// <summary>
	/// Where the bullets come out.
	/// </summary>
	[Property, Group( "Setup" )] public GameObject MuzzleGameObject { get; set; }

	/// <summary>
	/// Where casings and unfired rounds fly out.
	/// </summary>
	[Property, Group( "Setup" )] public GameObject EjectionPort { get; set; }

	/// <summary>
	/// A round of this gun as an object, see <see cref="LooseRound"/>: what an unfired round thrown out by the slide is.
	/// </summary>
	[Property, Group( "Setup" )] public GameObject RoundPrefab { get; set; }

	/// <summary>
	/// The magazine the gun spawns with, already in its magazine well. None for a gun loaded some other way.
	/// </summary>
	[Property, Group( "Setup" )] public GameObject MagazinePrefab { get; set; }

	/// <summary>
	/// Rounds per minute.
	/// </summary>
	[Property, Group( "Stats" )] public float RPM { get; set; } = 600;

	/// <summary>
	/// Keeps firing while the trigger's held. Off, like a pistol, each shot takes a fresh pull: let go of the trigger
	/// and squeeze it again.
	/// </summary>
	[Property, Group( "Stats" )] public bool Automatic { get; set; } = true;

	/// <summary>
	/// Damage dealt by each bullet.
	/// </summary>
	[Property, Group( "Stats" )] public float Damage { get; set; } = 12;

	/// <summary>
	/// How hard a bullet pushes what it hits.
	/// </summary>
	[Property, Group( "Stats" )] public float Force { get; set; } = 300;

	/// <summary>
	/// How far a bullet goes, in world units.
	/// </summary>
	[Property, Group( "Stats" )] public float MaxRange { get; set; } = 4096;

	/// <summary>
	/// The bullet's radius.
	/// </summary>
	[Property, Group( "Stats" )] public float BulletSize { get; set; } = 1;

	/// <summary>
	/// Bullets per shot, more than one for a shotgun's pellets. Each deals <see cref="Damage"/>.
	/// </summary>
	[Property, Group( "Stats" )] public int Pellets { get; set; } = 1;

	/// <summary>
	/// How far the bullets stray from the barrel's line, in degrees.
	/// </summary>
	[Property, Group( "Stats" )] public float Spread { get; set; } = 0;

	/// <summary>
	/// Worked by hand after every shot, like a pump or a bolt: the casing stays in the chamber until the
	/// <see cref="SlideReleaseSystem"/>'s part is pulled back, and the next round goes in as it goes forward.
	/// </summary>
	[Property, Group( "Stats" )] public bool ManualAction { get; set; }

	[Property, Group( "Sounds" )] public SoundEvent ShootSound { get; set; }

	[Property, Group( "Sounds" )] public SoundEvent DryFireSound { get; set; }

	/// <summary>
	/// How far the muzzle climbs on each shot, in degrees.
	/// </summary>
	[Property, Group( "Recoil" )] public RangedFloat KickPitch { get; set; } = new( 1f, 1.5f );

	/// <summary>
	/// How far the muzzle swings left or right on each shot, in degrees.
	/// </summary>
	[Property, Group( "Recoil" )] public RangedFloat KickYaw { get; set; } = new( -0.5f, 0.5f );

	/// <summary>
	/// How far the gun jumps back along its barrel on each shot, in inches.
	/// </summary>
	[Property, Group( "Recoil" )] public float KickBack { get; set; } = 0.3f;

	/// <summary>
	/// How fast the kick settles, per second: a third of it is left after 1 / this.
	/// </summary>
	[Property, Group( "Recoil" )] public float KickRecovery { get; set; } = 16f;

	/// <summary>
	/// The most the muzzle climbs, in degrees, however long the trigger's held.
	/// </summary>
	[Property, Group( "Recoil" )] public float MaxKick { get; set; } = 3f;

	/// <summary>
	/// A gun with a front grip held by one hand kicks this much harder, and settles half as fast.
	/// </summary>
	[Property, Group( "Recoil" )] public float OneHandedKickScale { get; set; } = 2f;

	[Property, Group( "Effects" )] public Color TracerColor { get; set; } = new Color( 1f, 0.85f, 0.6f, 0.5f );
	[Property, Group( "Effects" )] public float TracerWidth { get; set; } = 0.15f;
	/// <summary>
	/// How long a tracer stays drawn, in seconds.
	/// </summary>
	[Property, Group( "Effects" )] public float TracerLifetime { get; set; } = 0.05f;

	/// <summary>
	/// The flash made at the muzzle on each shot, on every machine. It removes itself.
	/// </summary>
	[Property, Group( "Effects" )] public GameObject MuzzleEffect { get; set; }

	[Property] public GunChamber Chamber { get; set; }

	[Property] public SlideReleaseSystem SlideReleaseSystem { get; set; }

	/// <summary>
	/// A magazine built into the gun, like a shotgun's tube, when it has no magazine that comes out.
	/// </summary>
	[Property] public InternalMagazine InternalMagazine { get; set; }

	/// <summary>
	/// A revolver's cylinder, in place of a chamber.
	/// </summary>
	[Property] public RevolverCylinder Cylinder { get; set; }

	/// <summary>
	/// Where the next round's fired from.
	/// </summary>
	public IGunChamber ActiveChamber => Cylinder.IsValid() ? Cylinder : Chamber.IsValid() ? Chamber : null;

	/// <summary>
	/// What's fired instead of bullets, like a rocket. The host makes it at the muzzle.
	/// </summary>
	[Property, Group( "Projectile" )] public GameObject ProjectilePrefab { get; set; }

	/// <summary>
	/// How fast <see cref="ProjectilePrefab"/> flies, in world units a second.
	/// </summary>
	[Property, Group( "Projectile" )] public float ProjectileSpeed { get; set; } = 1024f;

	/// <summary>
	/// A magazine going in chambers its round straight away, like a rocket into a launcher: there's nothing to rack.
	/// </summary>
	[Property, Group( "Projectile" )] public bool ChambersOnInsert { get; set; }

	/// <summary>
	/// An emptied magazine is used up and goes, like the rocket that was in the tube.
	/// </summary>
	[Property, Group( "Projectile" )] public bool ConsumesEmptyMagazine { get; set; }

	/// <summary>
	/// The last rocket fired, steered at what the muzzle points at while guided.
	/// </summary>
	[Sync( SyncFlags.FromHost )] RpgProjectile Projectile { get; set; }

	/// <summary>
	/// Rockets follow what the muzzle points at until they hit something. Toggled by clicking the grip hand's stick.
	/// </summary>
	[Property, Sync, Group( "Projectile" )] public bool IsGuided { get; set; }

	/// <summary>
	/// A shot throws its casing out of the ejection port: not when it's worked by hand, not from a revolver's cylinder,
	/// not for a rocket.
	/// </summary>
	bool EjectsOnShot => !ManualAction && !Cylinder.IsValid() && ProjectilePrefab is null;

	/// <summary>
	/// Where the chamber's fed from: the magazine in the gun, or the one built into it.
	/// </summary>
	public RoundStore AmmoSource => Magazine.IsValid() ? Magazine : InternalMagazine.IsValid() ? InternalMagazine : null;

	/// <summary>
	/// The magazine in the gun, if any.
	/// </summary>
	public GunMagazine Magazine { get; private set; }

	/// <summary>
	/// What this gun's rounds are.
	/// </summary>
	public Round RoundTemplate
	{
		get
		{
			if ( AmmoSource is { BulletPrefab: { } fromMagazine } ) return fromMagazine;
			if ( RoundPrefab?.GetComponent<LooseRound>() is { } loose ) return loose.Bullet with { Prefab = RoundPrefab };
			return null;
		}
	}

	TimeSince TimeSinceShoot { get; set; }
	TimeUntil TimeUntilNextDryFire { get; set; }

	/// <summary>
	/// The muzzle's swing (x) and climb (y) away from the hand's aim, in degrees. On the holder's machine.
	/// </summary>
	Vector2 _kick;

	/// <summary>
	/// How far back along the barrel the gun's pushed from the hand, in inches.
	/// </summary>
	float _kickBack;

	bool? _hasFrontGrip;

	/// <summary>
	/// The grip hand's trigger was down last frame, for a fresh pull on a gun that isn't <see cref="Automatic"/>.
	/// </summary>
	bool _triggerWasDown;

	/// <summary>
	/// The hand on the grip, on the holder's machine.
	/// </summary>
	public GunplayHand GripHand => PrimaryGrabPoint?.Hand;

	public override bool CanAccept( Attachable attachable )
	{
		// Only a magazine of our caliber goes in the magazine well
		if ( attachable.GetComponent<GunMagazine>() is not { } magazine ) return false;
		return RoundTemplate is not { } round || magazine.Caliber == round.Caliber;
	}

	/// <summary>
	/// What to load the gun with as it spawns, instead of filling it: how it was when its <see cref="VRGunItem"/> put it
	/// away. Set before it's spawned, on the host.
	/// </summary>
	public PhysicalGunState RestoreState { get; set; }

	/// <summary>
	/// Called on the machine that spawned the gun once it's loaded, magazine and all.
	/// </summary>
	public Action Ready { get; set; }

	protected override void OnStart()
	{
		base.OnStart();

		if ( Game.IsPlaying && !IsProxy )
			_ = SpawnReady();
	}

	/// <summary>
	/// Spawns ready to fire: its magazine in, a round chambered with the slide, pump or bolt home, and whatever feeds the
	/// chamber topped back up so nothing's missing. Or loaded as <see cref="RestoreState"/> says. Owner only.
	/// </summary>
	async Task SpawnReady()
	{
		try
		{
			await LoadOnSpawn();
		}
		finally
		{
			if ( this.IsValid() ) Ready?.Invoke();
		}
	}

	async Task LoadOnSpawn()
	{
		// The gun's parts and the magazine's rounds are set in their own start, which may come after ours
		await Task.Frame();
		if ( !this.IsValid() || IsProxy ) return;

		// Only the host can make networked objects
		var well = GetComponentsInChildren<AttachmentPoint>().FirstOrDefault( x => x.Interactable == this );
		var wantsMagazine = RestoreState?.HasMagazine ?? true;
		if ( MagazinePrefab is not null && wantsMagazine && !Magazine.IsValid() && well.IsValid() && (!Networking.IsActive || Networking.IsHost) )
		{
			var magazine = MagazinePrefab.Clone( new Transform( well.WorldPosition, well.WorldRotation ) );
			magazine.Tags.Add( "removable" );
			magazine.Tags.Add( VRDroppedAmmo.Tag );
			magazine.NetworkSpawn( true, null );

			// Straight in, before the well's trigger takes it with the click of a magazine pushed in by hand
			var attachable = magazine.GetComponent<Attachable>();
			if ( attachable is null || !well.TryAttach( attachable, playSound: false ) )
			{
				await Task.Frame();
				if ( !this.IsValid() || !magazine.IsValid() ) return;

				if ( attachable?.CurrentAttachmentPoint != well )
				{
					magazine.Destroy();
					return;
				}
			}

			// The magazine's rounds are counted in its own start
			await Task.Frame();
			if ( !this.IsValid() ) return;
		}

		if ( RestoreState is { } state )
		{
			state.Apply( this );
			return;
		}

		// Filled first: a rocket launcher tried to chamber its rocket as it went in, before the rocket had counted itself
		AmmoSource?.Refill();
		TryFeedFromMagazine();

		// A rocket's tube is what's fired, there's never a second one in it
		if ( !ConsumesEmptyMagazine )
			AmmoSource?.Refill();
	}

	protected override void OnDestroy()
	{
		// Left behind, the magazine would hang frozen where the gun was. The host can remove it whoever owns it.
		if ( Game.IsPlaying && (!Networking.IsActive || Networking.IsHost) && Magazine.IsValid() )
			Magazine.GameObject.Destroy();

		base.OnDestroy();
	}

	protected override void OnAttachableAdded( Attachable attachable, AttachmentPoint attachmentPoint )
	{
		if ( attachable.GetComponent<GunMagazine>() is { } magazine )
			Magazine = magazine;

		if ( IsProxy ) return;

		VRMode.Pulse( GripHand?.Controller, 0.3f, 0.3f );

		if ( ChambersOnInsert )
			TryFeedFromMagazine();
	}

	protected override void OnAttachableRemoved( Attachable attachable, AttachmentPoint attachmentPoint )
	{
		if ( attachable.GetComponent<GunMagazine>() is { } magazine && magazine == Magazine )
			Magazine = null;
	}

	protected override Rotation GetHoldRotation()
	{
		return base.GetHoldRotation() * Rotation.From( -_kick.y, _kick.x, 0 );
	}

	protected override Vector3 GetHoldOffset()
	{
		return MuzzleGameObject.IsValid() ? MuzzleGameObject.WorldRotation.Backward * _kickBack : Vector3.Zero;
	}

	protected override void OnFixedUpdate()
	{
		// Settled on the physics step that applies it, so the recovery doesn't hang on the frame rate
		var settle = MathF.Exp( -CalcRecoilDecay() * Time.Delta );
		_kick *= settle;
		_kickBack *= settle;

		base.OnFixedUpdate();
	}

	/// <summary>
	/// A long gun held by its grip alone, its front grip free.
	/// </summary>
	bool IsUnsupported => SecondaryGrabPoint is null
		&& (_hasFrontGrip ??= GetComponentsInChildren<GrabPoint>( true ).Any( x => x.Tags.Has( "secondary" ) ));

	float CalcKickScale() => IsUnsupported ? OneHandedKickScale : 1f;

	float CalcRecoilDecay() => IsUnsupported ? KickRecovery * 0.5f : KickRecovery;

	/// <summary>
	/// Throws the gun off the hand's aim; the hold springs it back. Owner only.
	/// </summary>
	void AddKick()
	{
		var scale = CalcKickScale();
		var kick = new Vector2( Game.Random.Float( KickYaw.Min, KickYaw.Max ), Game.Random.Float( KickPitch.Min, KickPitch.Max ) );

		// Bounded, so a held trigger can't walk the muzzle off the hand's aim
		_kick = (_kick + kick * scale).ClampLength( MaxKick * scale );
		_kickBack = MathF.Min( _kickBack + KickBack * scale, KickBack * scale * 2f );
	}

	void TryDetachMagazine()
	{
		Magazine?.Attachable?.Detach();
	}

	/// <summary>
	/// Chambers a round from the magazine. Owner only.
	/// </summary>
	public bool TryFeedFromMagazine()
	{
		if ( ActiveChamber is not { } chamber || AmmoSource is not { } source ) return false;
		return chamber.Feed( source ) > 0;
	}

	/// <summary>
	/// Throws out what's in the chamber, for the slide being pulled back: the casing of the round just fired, or the round
	/// in it, unfired. Owner only.
	/// </summary>
	internal void TryEjectFromChamber()
	{
		if ( ActiveChamber is not { } chamber ) return;

		if ( chamber.EjectSpentCasing() )
		{
			BroadcastCasing();
			return;
		}

		if ( chamber.Eject() is null || !EjectionPort.IsValid() ) return;

		var velocity = (EjectionPort.WorldRotation.Right * 150f + EjectionPort.WorldRotation.Up * 100f) + (Rigidbody?.Velocity ?? 0f);
		SpawnLooseRound( EjectionPort.WorldPosition, EjectionPort.WorldRotation, velocity );
	}

	/// <summary>
	/// Clients can't create networked objects: the host makes the round that flew out.
	/// </summary>
	[Rpc.Host]
	void SpawnLooseRound( Vector3 position, Rotation rotation, Vector3 velocity )
	{
		if ( RoundPrefab is null ) return;
		if ( !Rpc.Caller.IsHost && VRPlayer.Get( Player.FindForConnection( Rpc.Caller ) ) is null ) return;

		var go = RoundPrefab.Clone( new Transform( position, rotation ) );
		go.Tags.Add( "removable" );
		go.NetworkSpawn( true, null );

		if ( go.GetComponent<Rigidbody>() is { } body )
			body.Velocity = velocity;
	}

	float RPMToSeconds() => 60f / RPM;

	Ray WeaponRay => new( MuzzleGameObject.WorldPosition, MuzzleGameObject.WorldRotation.Forward );

	bool CanShoot()
	{
		if ( SlideReleaseSystem?.IsPulled ?? false )
		{
			TryDryShoot();
			return false;
		}

		// A bolt that isn't home doesn't fire, and doesn't click either
		if ( ManualAction && SlideReleaseSystem.IsValid() && !SlideReleaseSystem.IsClosed )
			return false;

		return TimeSinceShoot >= RPMToSeconds();
	}

	protected override void OnUpdate()
	{
		if ( IsProxy || GripHand is not { } hand || hand.Controller is not { } controller )
		{
			_triggerWasDown = false;
			return;
		}

		var triggerDown = hand.IsTriggerDown();
		var pulled = triggerDown && !_triggerWasDown;
		_triggerWasDown = triggerDown;

		// Clicking a menu with the laser doesn't fire
		if ( hand.Owner?.PointingAtUI ?? false ) return;

		if ( Automatic ? triggerDown : pulled )
			TryShoot();

		if ( ProjectilePrefab is not null )
		{
			if ( hand.Owner?.StickClicked( controller ) ?? false )
				ToggleGuidance();

			// Like the RPG it's modelled on, the rocket follows the muzzle all the way, not just while the trigger's held
			if ( IsGuided )
				GuideProjectile();
		}

		if ( controller.ButtonB.IsPressed )
			TryDetachMagazine();
	}

	void TryDryShoot()
	{
		if ( !TimeUntilNextDryFire ) return;

		GunplaySounds.Play( DryFireSound, WorldPosition );
		TimeUntilNextDryFire = 0.5f;
	}

	/// <summary>
	/// Fires the chambered round, if there is one. Owner only.
	/// </summary>
	public void TryShoot()
	{
		if ( IsProxy || !MuzzleGameObject.IsValid() || !CanShoot() ) return;

		TimeSinceShoot = 0;

		if ( ActiveChamber?.Eject() is null )
		{
			TryDryShoot();
			return;
		}

		// The shot leaves where the hand aims: only the ones after it feel its kick
		var ray = WeaponRay;
		AddKick();

		VRMode.Pulse( GripHand?.Controller, 0.8f, 0.6f );
		if ( SecondaryGrabPoint?.Hand?.Controller is { } support )
			VRMode.Pulse( support, 0.5f, 0.5f );

		var seed = Game.Random.Int( 0, int.MaxValue - 1 );
		Shoot( ray.Position, ray.Forward, seed, EjectsOnShot );

		if ( ProjectilePrefab is null )
			ClaimHits( ray, seed );

		// The rocket's gone from the tube
		if ( ConsumesEmptyMagazine && Magazine.IsValid() && !Magazine.HasAmmo )
		{
			var spent = Magazine;
			spent.Attachable.Detach();
			DestroyOnHost( spent.GameObject );
		}

		// Worked by hand: the casing waits in the chamber for the pump or the bolt
		if ( ManualAction )
		{
			ActiveChamber.LeaveSpentCasing();
			return;
		}

		// The next round comes up from the magazine, or the slide locks back on an empty one
		if ( !TryFeedFromMagazine() )
			SlideReleaseSystem?.PullManually();
	}

	/// <summary>
	/// The directions of a shot's bullets, from its seed: the same on every machine, so effects and damage agree.
	/// </summary>
	IEnumerable<Vector3> BulletDirections( Vector3 forward, int seed )
	{
		var count = Math.Max( Pellets, 1 );
		if ( Spread <= 0f )
		{
			for ( var i = 0; i < count; i++ ) yield return forward;
			yield break;
		}

		var random = new Random( seed );
		var look = Rotation.LookAt( forward );
		for ( var i = 0; i < count; i++ )
		{
			// Evenly over the cone's disc, not bunched in its middle
			var angle = MathF.Sqrt( (float)random.NextDouble() ) * Spread;
			var around = (float)random.NextDouble() * 360f;
			yield return look * (Rotation.FromRoll( around ) * Rotation.FromYaw( angle )).Forward;
		}
	}

	/// <summary>
	/// Clients can't destroy networked objects: the host does it.
	/// </summary>
	[Rpc.Host]
	static void DestroyOnHost( GameObject gameObject )
	{
		if ( gameObject.IsValid() && gameObject.GetComponent<GunMagazine>().IsValid() )
			gameObject.Destroy();
	}

	/// <summary>
	/// The host makes the rocket at the muzzle, fired by whoever pulled the trigger.
	/// </summary>
	void LaunchProjectile( Ray ray, Player shooter )
	{
		if ( ProjectilePrefab is null ) return;

		var go = ProjectilePrefab.Clone( new Transform( ray.Position + ray.Forward * 8f, Rotation.LookAt( ray.Forward ) ) );
		if ( go.GetComponent<RpgProjectile>() is not { } projectile )
		{
			go.Destroy();
			return;
		}

		projectile.Instigator = shooter;

		// The rocket leaves the barrel slowly before it ignites, and would hit the launcher still in the hand
		if ( Rigidbody.IsValid() )
			go.AddComponent<PhysicsFilter>().Body = Rigidbody.GameObject;

		projectile.LaunchFromHand( ray.Forward, ProjectileSpeed );
		go.NetworkSpawn();
		Projectile = projectile;
	}

	/// <summary>
	/// Switches guidance on or off, with a buzz to tell which: a long one for on, a short one for off. Owner only.
	/// </summary>
	void ToggleGuidance()
	{
		IsGuided = !IsGuided;
		VRMode.Pulse( GripHand?.Controller, 0.5f, IsGuided ? 0.3f : 0.1f );
	}

	/// <summary>
	/// Steers the last rocket fired at what the muzzle points at, until it hits something. Owner only.
	/// </summary>
	void GuideProjectile()
	{
		if ( !Projectile.IsValid() || !MuzzleGameObject.IsValid() ) return;

		var ray = WeaponRay;
		var tr = Scene.Trace.Ray( ray, 16384f )
			.IgnoreGameObjectHierarchy( GameObject.Root )
			.WithoutTags( "trigger", "projectile" )
			.Run();

		Projectile.UpdateWithTarget( tr.Hit ? tr.HitPosition : ray.Position + ray.Forward * 16384f );
	}

	/// <summary>
	/// A casing thrown out of the chamber by hand, on every machine.
	/// </summary>
	[Rpc.Broadcast]
	void BroadcastCasing() => EjectCasing();

	/// <summary>
	/// Whoever fired is a VR player, or the host.
	/// </summary>
	static bool IsVRCaller( out Player shooter )
	{
		shooter = Player.FindForConnection( Rpc.Caller );
		return Rpc.Caller.IsHost || VRPlayer.Get( shooter ) is not null;
	}

	/// <summary>
	/// The shooter's machine says what each bullet hit, as it saw it: the host's view of a moving target is a ping
	/// behind, and a trace there missed what the shooter had in their sights. Owner only.
	/// </summary>
	void ClaimHits( Ray ray, int seed )
	{
		var shooter = GripHand?.Owner?.Player;

		foreach ( var bullet in BulletDirections( ray.Forward, seed ) )
		{
			var tr = BulletTrace( new Ray( ray.Position, bullet ), shooter );
			if ( !tr.Hit ) continue;

			// Where on the target, so the host finds that spot wherever the target is on its machine
			var target = tr.GameObject;
			var point = target.IsValid() ? target.WorldTransform.PointToLocal( tr.HitPosition ) : tr.HitPosition;
			ClaimHit( target, point, ray.Position, bullet );
		}
	}

	/// <summary>
	/// The host deals a bullet's damage, as the player who fired: traced again from the muzzle at the spot the shooter
	/// hit on the target, or along the bullet's path for a target the host doesn't know.
	/// </summary>
	[Rpc.Host]
	void ClaimHit( GameObject target, Vector3 localPoint, Vector3 origin, Vector3 direction )
	{
		if ( !IsVRCaller( out var shooter ) ) return;

		var attacker = shooter.IsValid() ? shooter.GameObject : GameObject;
		var tr = BulletTrace( new Ray( origin, direction.Normal ), shooter );

		if ( target.IsValid() )
		{
			var aim = target.WorldTransform.PointToWorld( localPoint );
			if ( origin.Distance( aim ) > MaxRange + 64f ) return;

			var claimed = BulletTrace( new Ray( origin, (aim - origin).Normal ), shooter );

			// A little wider for a spot that's moved under the bullet with the target's animation
			if ( claimed.GameObject?.Root != target.Root )
				claimed = BulletTrace( Scene, new Ray( origin, (aim - origin).Normal ), MaxRange, MathF.Max( BulletSize, 4f ), GameObject, shooter );

			if ( claimed.Hit ) tr = claimed;
		}

		// Our own trace, past the gun: the engine's only leaves out the shooter, and the bullet, as wide as it is,
		// started out in the gun's own barrel and hit that
		BaseCombatWeapon.ShootBullet( tr, Damage, Force, attacker, GameObject, null, true );
	}

	/// <summary>
	/// A shot, on every machine: its effects everywhere. A rocket's made by the host; a bullet's damage comes from
	/// <see cref="ClaimHit"/>.
	/// </summary>
	[Rpc.Broadcast]
	void Shoot( Vector3 origin, Vector3 direction, int seed, bool ejectCasing )
	{
		if ( ProjectilePrefab is not null )
		{
			if ( (Networking.IsHost || !Networking.IsActive) && IsVRCaller( out var shooter ) )
				LaunchProjectile( new Ray( origin, direction.Normal ), shooter );

			DoShootEffects();
			return;
		}

		var caller = Player.FindForConnection( Rpc.Caller );

		foreach ( var bullet in BulletDirections( direction.Normal, seed ) )
		{
			var ray = new Ray( origin, bullet );
			var tr = BulletTrace( ray, caller );

			if ( tr.Hit )
				CreateImpactEffects( tr.GameObject, tr.Surface, tr.EndPosition, tr.Normal );

			DoTracer( ray.Position, tr.EndPosition );
		}

		DoShootEffects();
		SlideReleaseSystem?.OnShot();
		if ( ejectCasing ) EjectCasing();
	}

	/// <summary>
	/// A bullet's path, past this gun and whoever fired it.
	/// </summary>
	internal static SceneTraceResult BulletTrace( Scene scene, Ray ray, float range, float size, GameObject self, Player shooter )
	{
		var trace = scene.Trace.Ray( ray, range )
			.Size( size )
			.IgnoreGameObjectHierarchy( self.Root )
			.WithoutTags( "trigger" )
			.UseHitboxes();

		if ( shooter.IsValid() )
			trace = trace.IgnoreGameObjectHierarchy( shooter.GameObject );

		return trace.Run();
	}

	SceneTraceResult BulletTrace( Ray ray, Player shooter ) => BulletTrace( Scene, ray, MaxRange, BulletSize, GameObject, shooter );

	void EjectCasing()
	{
		if ( !EjectionPort.IsValid() || RoundTemplate is not { } round ) return;

		var casing = (round with { IsSpent = true }).CreateCasing( EjectionPort.WorldPosition, EjectionPort.WorldRotation );
		if ( casing?.GetComponent<Rigidbody>() is not { } body ) return;

		var port = EjectionPort.WorldRotation;
		body.Velocity = (Rigidbody?.Velocity ?? 0f) + port.Right * 150f + port.Up * Game.Random.Float( 60f, 120f );
		body.AngularVelocity = casing.WorldRotation.Forward * 10f;
	}

	static void DestroyAfter( GameObject gameObject, float seconds )
	{
		if ( !gameObject.IsValid() ) return;

		var effect = gameObject.Components.GetOrCreate<TemporaryEffect>();
		effect.DestroyAfterSeconds = seconds;
	}

	/// <summary>
	/// The surface's bullet impact effect, decal and sound.
	/// </summary>
	void CreateImpactEffects( GameObject hitObject, Surface surface, Vector3 pos, Vector3 normal )
	{
		if ( surface is null ) return;

		if ( surface.PrefabCollection.BulletImpact is GameObject impactPrefab )
		{
			var impact = impactPrefab.Clone( new Transform( pos + normal, Rotation.LookAt( normal ) ) );
			DestroyAfter( impact, 5f );
		}

		if ( surface.PrefabCollection.BulletImpactDecal is GameObject decalPrefab )
		{
			var decal = decalPrefab.Clone( new Transform( pos + normal, Rotation.LookAt( -normal ) ) );

			// Stays on what it hit as that moves
			if ( hitObject.IsValid() )
				decal.SetParent( hitObject, true );

			DestroyAfter( decal, 30f );
		}

		if ( surface.SoundCollection.Bullet is SoundEvent impactSound )
			Sound.Play( impactSound, pos );
	}

	void DoShootEffects()
	{
		DoMuzzleEffect();

		if ( ShootSound is null ) return;

		// At the muzzle, for the shooter too. Not ListenLocal: that puts the listener at 0,0,0, so the muzzle's world
		// position read as that far from the shooter's head, and the shot faded out with the distance.
		Sound.Play( ShootSound, MuzzleGameObject.WorldPosition );
	}

	void DoMuzzleEffect()
	{
		if ( MuzzleEffect is null || !MuzzleGameObject.IsValid() ) return;

		var flash = MuzzleEffect.Clone( new CloneConfig
		{
			Parent = MuzzleGameObject,
			Transform = new Transform( Vector3.Zero ),
			StartEnabled = false
		} );
		flash.NetworkMode = NetworkMode.Never;
		flash.Flags |= GameObjectFlags.NotSaved;

		// Its particles are in world space, so a gun swung in the hand would leave the flash hanging behind it
		foreach ( var effect in flash.GetComponentsInChildren<ParticleEffect>( true ) )
			effect.LocalSpace = 1.0f;

		flash.Enabled = true;
	}

	void DoTracer( Vector3 startPosition, Vector3 endPosition )
	{
		var origin = MuzzleGameObject.IsValid() ? MuzzleGameObject.WorldPosition : startPosition;

		var gameObject = Scene.CreateObject();
		gameObject.Name = "Tracer";
		gameObject.NetworkMode = NetworkMode.Never;
		gameObject.Flags |= GameObjectFlags.NotSaved;
		gameObject.WorldPosition = origin;

		var line = gameObject.AddComponent<LineRenderer>();
		line.UseVectorPoints = true;
		line.VectorPoints = new() { origin, endPosition };
		line.Color = TracerColor;
		line.Width = TracerWidth;
		line.Additive = true;
		line.Opaque = false;
		line.Lighting = false;
		line.CastShadows = false;

		DestroyAfter( gameObject, TracerLifetime );
	}
}
