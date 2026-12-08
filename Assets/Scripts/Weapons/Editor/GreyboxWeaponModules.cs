using UnityEngine;

// Which weapon modules each greybox prototype is made of. Shared by the authoring tools
// (GreyboxArmWeaponSetup, GreyboxShoulderWeaponSetup) and the legacy migration, so both
// always build the same weapons.
public static class GreyboxWeaponModules
{
    public static T Ensure<T>(GameObject root, out bool added) where T : Component
    {
        var existing = root.GetComponent<T>();
        added = existing == null;
        return added ? root.AddComponent<T>() : existing;
    }

    public static T Ensure<T>(GameObject root) where T : Component => Ensure<T>(root, out _);

    // Arm prototypes 5-13 by index 0-8: Minigun, Hook, Hammer, Spear, Shotgun, Supersword, Scythe, Punchy Arm, Metal Blades.
    // Melee arms get an exact hit box; the others keep the shared projectile behaviour plus their module.
    public static void ConfigureArm(GameObject root, int index, PartData data)
    {
        if (index == 0) Ensure<SpreadProfile>(root);
        if (index == 1) Ensure<HookPull>(root);
        if (index == 4) Ensure<ShotgunPattern>(root);
        if (data != null && data.subtype == PartSubtype.Melee)
        {
            var profile = Ensure<MeleeHitboxProfile>(root);
            if (index == 7) profile.strikes = 3;
        }
        if (index == 6) Ensure<Lifesteal>(root);
    }

    // Shoulder prototypes 3-9 by index 0-6: Shield, Giant Rock, Fishing Line, Mortar, Katyusha, Tentacles, Tesla Coil.
    // Fishing Line is a plain projectile and needs no module.
    public static void ConfigureShoulder(GameObject root, int index, Material debugMaterial)
    {
        WeaponActionModule action = null;
        switch (index)
        {
            case 0: action = Ensure<ShieldAction>(root); break;
            case 1: action = Ensure<RingSweepAction>(root); break;
            case 3: Ensure<ArcTrajectory>(root); break;
            case 4: Ensure<SalvoPattern>(root); break;
            case 5: action = Ensure<TentacleStrikeAction>(root); break;
            case 6: action = Ensure<ChainLightningAction>(root); break;
        }
        if (action != null) action.debugMaterial = debugMaterial;
    }
}
