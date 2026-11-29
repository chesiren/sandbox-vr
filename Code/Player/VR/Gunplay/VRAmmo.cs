/// <summary>
/// How physical ammo maps onto the inventory's reserve: each caliber is an ammo type, counted in rounds. The ammo
/// pouch hands out a gun's magazine, clip or round filled from it, and takes them back into it.
/// </summary>
public static class VRAmmo
{
	static readonly Dictionary<RoundCaliber, string> Types = new()
	{
		{ RoundCaliber.Nine, "ammo/9mm.ammo" },
		{ RoundCaliber.FortyFive, "ammo/45.ammo" },
		{ RoundCaliber.FiveFiveSix, "ammo/rifle.ammo" },
		{ RoundCaliber.SevenSixTwo, "ammo/sniper.ammo" },
		{ RoundCaliber.ThreeFiftySeven, "ammo/357.ammo" },
		{ RoundCaliber.TwelveGauge, "ammo/shotgun.ammo" },
		{ RoundCaliber.Rocket, "ammo/rocket.ammo" },
	};

	// Guns loaded without a magazine take these from the pouch instead
	static readonly Dictionary<RoundCaliber, string> Clips = new()
	{
		{ RoundCaliber.ThreeFiftySeven, "weapons/vr/revolver/speedloader_357.prefab" },
		{ RoundCaliber.TwelveGauge, "weapons/vr/spaghellim4/speedstrip_12g.prefab" },
	};

	/// <summary>
	/// How many reloads a gun comes with when it first goes into the inventory.
	/// </summary>
	public const int StartingReloads = 3;

	public static BaseAmmoResource TypeFor( RoundCaliber caliber ) =>
		Types.TryGetValue( caliber, out var path ) ? ResourceLibrary.Get<BaseAmmoResource>( path ) : null;

	/// <summary>
	/// What <paramref name="gun"/> fires. A launcher with no rocket in says it through its rocket's prefab.
	/// </summary>
	public static RoundCaliber CaliberOf( PhysicalGun gun ) =>
		gun.RoundTemplate?.Caliber ?? gun.MagazinePrefab?.GetComponent<RoundStore>( true )?.Caliber ?? RoundCaliber.None;

	/// <summary>
	/// What the ammo pouch hands out for <paramref name="gun"/>: its magazine, a clip for a gun loaded by hand, or a
	/// single round.
	/// </summary>
	public static GameObject ReloadPrefabFor( PhysicalGun gun )
	{
		if ( gun.MagazinePrefab is not null ) return gun.MagazinePrefab;
		if ( Clips.TryGetValue( CaliberOf( gun ), out var clip ) ) return GameObject.GetPrefab( clip );
		return gun.RoundPrefab;
	}

	/// <summary>
	/// How many rounds one of <paramref name="prefab"/> holds.
	/// </summary>
	public static int CapacityOf( GameObject prefab ) => prefab?.GetComponent<RoundStore>( true )?.BulletCapacity ?? 1;

	/// <summary>
	/// The caliber and number of live rounds in an ammo object: a magazine, a clip or a loose round. None for
	/// anything else.
	/// </summary>
	public static (RoundCaliber Caliber, int Rounds)? RoundsIn( GameObject ammo )
	{
		if ( !ammo.IsValid() ) return null;
		if ( ammo.GetComponent<RoundStore>() is { } store and (GunMagazine or AmmoClip) ) return (store.Caliber, store.BulletCount);
		if ( ammo.GetComponent<LooseRound>() is { Consumed: false } round ) return (round.Bullet.Caliber, 1);
		return null;
	}
}
