/// <summary>
/// What's loaded in a physical gun, kept by its <see cref="VRGunItem"/> while it's put away: the gun itself is gone
/// until it's taken out again. The round types come from the gun's prefab.
/// </summary>
public sealed class PhysicalGunState
{
	/// <summary>
	/// A magazine was in the well.
	/// </summary>
	public bool HasMagazine { get; set; }

	public int MagazineRounds { get; set; }

	/// <summary>
	/// Rounds in a magazine built into the gun, like a shotgun's tube.
	/// </summary>
	public int InternalRounds { get; set; }

	public int ChamberRounds { get; set; }

	public bool SpentCasing { get; set; }

	/// <summary>
	/// A revolver's chambers, two bits each, see <see cref="RevolverCylinder"/>.
	/// </summary>
	public int CylinderContents { get; set; }

	public int CylinderCurrent { get; set; }

	public bool LaserOn { get; set; }

	public bool Guided { get; set; }

	/// <summary>
	/// Reads what's in <paramref name="gun"/>, on any machine: everything kept is synced.
	/// </summary>
	public static PhysicalGunState Capture( PhysicalGun gun )
	{
		var state = new PhysicalGunState
		{
			HasMagazine = gun.Magazine.IsValid(),
			MagazineRounds = gun.Magazine.IsValid() ? gun.Magazine.BulletCount : 0,
			InternalRounds = gun.InternalMagazine.IsValid() ? gun.InternalMagazine.BulletCount : 0,
			ChamberRounds = gun.Chamber.IsValid() ? gun.Chamber.ChamberCount : 0,
			SpentCasing = gun.Chamber.IsValid() && gun.Chamber.HasSpentCasing,
			LaserOn = gun.GetComponentInChildren<LaserPointerComponent>( true ) is { IsEnabled: true },
			Guided = gun.IsGuided,
		};

		if ( gun.Cylinder.IsValid() )
		{
			state.CylinderContents = gun.Cylinder.SavedContents;
			state.CylinderCurrent = gun.Cylinder.Current;
		}

		return state;
	}

	/// <summary>
	/// Loads <paramref name="gun"/> as it was. Its owner only, once its magazine is in.
	/// </summary>
	public void Apply( PhysicalGun gun )
	{
		gun.Magazine?.Restore( MagazineRounds );
		gun.InternalMagazine?.Restore( InternalRounds );
		gun.Chamber?.Restore( ChamberRounds, SpentCasing );
		gun.Cylinder?.Restore( CylinderContents, CylinderCurrent );

		if ( gun.GetComponentInChildren<LaserPointerComponent>( true ) is { } laser )
			laser.IsEnabled = LaserOn;

		gun.IsGuided = Guided;
	}
}
