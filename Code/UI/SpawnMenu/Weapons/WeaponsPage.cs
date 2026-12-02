[Title( "#spawnmenu.tab.weapons" ), Order( 2010 ), Icon( "target" )]
public class WeaponsPage : BaseSpawnMenu
{
	protected override void Rebuild()
	{
		AddOption( "apps", "#spawnmenu.entity.all", () => new EntityListLocal { Category = "Weapon" } );
		AddOption( "sports_martial_arts", "#spawnmenu.weapon.melee", () => new EntityListLocal { Category = "Weapon/Melee" } );
		AddOption( "handyman", "#spawnmenu.weapon.utility", () => new EntityListLocal { Category = "Weapon/Utility" } );
		AddOption( "target", "#spawnmenu.weapon.weapons", () => new EntityListLocal { Category = "Weapon", IncludeSubcategories = false } );

		// The guns worked by hand: everyone sees them, only VR players can spawn them, see VROnlySpawnGate
		AddOption( "vrpano", "#vr.spawnmenu.weapons", () => new EntityListLocal { Category = "Weapon/VR" } );

		AddMountedSections( MountedPrefabs.WeaponTag, entity => SpawnMenuCategory.Matches( entity.Category, "Weapon" ) );
	}
}
