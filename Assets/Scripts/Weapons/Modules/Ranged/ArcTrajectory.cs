using UnityEngine;

// Lobs each shot in a ballistic arc that lands on the aim point (a mortar). Horizontal speed is
// still the PartData Projectile Speed. Works for any wielder, player or enemy.
[AddComponentMenu("Weapons/Ranged/Arc Trajectory")]
public sealed class ArcTrajectory : WeaponModule, IProjectileModifier
{
    [Min(.1f)] public float mortarGravity = 25;
    [Min(.05f)] public float mortarMinimumFlight = .55f;

    public void ConfigureProjectile(MechProjectile projectile, Vector3 aimPoint)
        => projectile.ConfigureArc(aimPoint, mortarGravity, mortarMinimumFlight);
}
