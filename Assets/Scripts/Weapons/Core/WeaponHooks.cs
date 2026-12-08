using System;
using System.Collections.Generic;
using UnityEngine;

// Extension points of the weapon pipeline. A weapon is a Part (identity + PartData stats) plus any
// number of WeaponModule components implementing these hooks. Each hook is optional: a part with
// no modules is a plain projectile, splash or melee weapon driven purely by its stats.
//
//   Attack admitted ──► IWeaponAction? ──yes──► the module performs the whole attack
//                            │ no
//                            ├─ ranged ─► IShotPattern ─► RangedAttack.Fire ─► IProjectileModifier
//                            │                                   └─ on impact ─► IProjectileImpactHandler
//                            └─ melee ──► IMeleeProfile (hit box, strikes) ─► IDamageDealtHandler
//   Aiming (crosshair, accuracy) also reads ISpreadProfile.

// Replaces the standard ranged/melee attack with the module's own action (shield, ring, tentacle, chain).
public interface IWeaponAction
{
    bool TryAttack(IWeaponUser user);
    // Keep attacking while the button is held, rather than once per press.
    bool RepeatsWhileHeld { get; }
}

// What a ranged volley needs to plan its projectiles.
public readonly struct ShotRequest
{
    public readonly Part Part;
    public readonly Vector3 Muzzle;
    // The intended aim point (locked target or what the crosshair looks at).
    public readonly Vector3 Center;
    public readonly float Range;
    // Accuracy spread half-angle for this weapon at Center, in degrees.
    public readonly float SpreadAngle;
    readonly Func<Vector3, float, Vector3> scatter;

    public ShotRequest(Part part, Vector3 muzzle, Vector3 center, float range, float spreadAngle, Func<Vector3, float, Vector3> scatter)
    {
        Part = part; Muzzle = muzzle; Center = center; Range = range; SpreadAngle = spreadAngle; this.scatter = scatter;
    }

    // A random point within angle degrees around point, as seen by the wielder's aim.
    public Vector3 Scatter(Vector3 point, float angle) => scatter != null ? scatter(point, angle) : point;
}

// One projectile of a volley: where it launches and what it aims at.
public readonly struct PlannedShot
{
    public readonly Vector3 Launch, AimPoint;
    public PlannedShot(Vector3 launch, Vector3 aimPoint) { Launch = launch; AimPoint = aimPoint; }
}

// How many projectiles one admitted shot launches and where each goes (shotgun pellets, rocket salvo).
public interface IShotPattern
{
    // Fills shots. damageShare multiplies each projectile's damage; ammunitionCost is spent once for the volley.
    void Plan(in ShotRequest request, List<PlannedShot> shots, out float damageShare, out int ammunitionCost);
}

// Changes how a weapon's shots scatter and how wide the crosshair draws.
public interface ISpreadProfile
{
    // Extra cone (degrees) on top of the head's accuracy spread, shown in the crosshair.
    float ExtraSpreadAngle { get; }
    // The volley's centre scatters by head accuracy only; the extra cone applies per projectile.
    bool CenterUsesHeadSpreadOnly { get; }
    // Overrides the wielder's shot-spread fraction of the crosshair circle; null keeps the default.
    float? ShotRadiusFraction { get; }
}

// Adjusts each projectile before it launches (a mortar's arc, for example).
public interface IProjectileModifier
{
    void ConfigureProjectile(MechProjectile projectile, Vector3 aimPoint);
}

// Reacts after one of the weapon's projectiles resolves its impact (the hook reeling its wielder in).
public interface IProjectileImpactHandler
{
    void OnProjectileImpact(IWeaponUser user, MechProjectileImpact impact);
}

// Exact melee hit box and strike rhythm, instead of the wielder's shared box and reach assist.
public interface IMeleeProfile
{
    // World-metre box: width, height, and depth from the part's Range.
    Vector3 HitboxSize(Part part, float metresPerGolem);
    // Hits per swing (a punch combo strikes several times).
    int Strikes { get; }
    // Seconds between the strikes of one swing.
    float StrikeInterval(Part part);
}

// Reacts to the damage the weapon actually dealt (lifesteal, for example).
public interface IDamageDealtHandler
{
    void OnDamageDealt(IWeaponUser user, CombatHealth victim, float amount);
}
