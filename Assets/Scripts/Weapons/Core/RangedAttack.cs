using System;
using System.Collections.Generic;
using UnityEngine;

// Fires one projectile from a Projectile or Splash part. Damage, fire rate, magazine, reload, speed,
// size, colour, model and splash all come from the part's stats; the shot uses one round and may start a reload.
// Enemies pass multipliers to scale damage and projectile speed; the player uses the stats as-is.
// Shared by every wielder, so projectile modules (IProjectileModifier) work for players and enemies alike.
public static class RangedAttack
{
    static readonly List<IProjectileModifier> modifiers = new List<IProjectileModifier>();

    public static MechProjectile Fire(Part part, Transform owner, Vector3 muzzle, Vector3 aimPoint, Vector3 fallbackDirection,
        float range, LayerMask layers, Material fallbackMaterial,
        Action<MechProjectileImpact> onImpact, float damageMultiplier = 1f, float speedMultiplier = 1f, bool consumeRound = true,
        int ammunitionCost = 1)
    {
        var stats = part.Stats;
        Vector3 direction = (aimPoint - muzzle).normalized;
        if (direction.sqrMagnitude < 0.001f) direction = fallbackDirection;
        if (consumeRound) part.Consume(stats.ShotInterval, true, stats.GetStat(StatType.Reload), stats.MagazineSize, ammunitionCost);
        float size = Mathf.Max(0.01f, stats.GetStat(StatType.ProjectileSize));
        var projectile = MechProjectile.Create(stats.projectilePrefab, stats.partName + " Projectile",
            new Vector3(owner.position.x, muzzle.y, owner.position.z), size, fallbackMaterial, stats.projectileColor);
        projectile.Source = part;
        projectile.Subtype = stats.subtype;
        // Subscribe before Launch: a wall intersecting the muzzle can impact immediately.
        projectile.ImpactResolved += onImpact;
        bool splashes = stats.subtype == PartSubtype.Splash;
        float splash = splashes ? Mathf.Max(0f, stats.GetStat(StatType.SplashRadius)) : 0f;
        float splashDamage = splashes ? Mathf.Max(0f, stats.GetStat(StatType.SplashDamage) * Mathf.Max(0f, damageMultiplier)) : 0f;
        projectile.ConfigureSplash(splash, splashDamage);
        projectile.ConfigurePiercing(stats.piercingProjectile, stats.maximumPiercedTargets);
        // Weapon modules shape the shot before launch (a mortar's arc, for example).
        WeaponModules.FindAll(part, modifiers);
        foreach (var modifier in modifiers) modifier.ConfigureProjectile(projectile, aimPoint);
        projectile.Launch(owner, direction, stats.GetStat(StatType.ProjectileSpeed) * Mathf.Max(0.01f, speedMultiplier),
            Mathf.Max(0f, stats.GetStat(StatType.Damage) * Mathf.Max(0f, damageMultiplier)),
            size, range, layers, muzzle);
        CombatVisualEvents.ReportShot(projectile, muzzle, owner);
        return projectile;
    }
}
