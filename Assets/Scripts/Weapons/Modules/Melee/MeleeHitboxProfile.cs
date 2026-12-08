using UnityEngine;

// An exact melee box (world metres; depth is the part's Range) with no reach assist, and an
// optional combo of several strikes per swing (Punchy Arm). Splash Radius / Splash Damage stats add
// a secondary sphere at the box's far face. Each target is hit at most once per strike sequence.
[AddComponentMenu("Weapons/Melee/Melee Hitbox Profile")]
public sealed class MeleeHitboxProfile : WeaponModule, IMeleeProfile
{
    [Header("Hit box (world metres)")]
    [Min(.1f)] public float meleeWidth = 2;
    [Min(.1f)] public float meleeHeight = 3;
    [Header("Combo")]
    [Tooltip("Hits per swing. More than one makes a rapid punch combo.")]
    [Min(1)] public int strikes = 1;
    [Tooltip("Seconds between the strikes of one swing (capped below half the swing interval).")]
    [Range(.05f, .49f)] public float strikeSpacing = .2f;

    public int Strikes => Mathf.Max(1, strikes);

    public Vector3 HitboxSize(Part part, float metresPerGolem) => new Vector3(Mathf.Max(.1f, meleeWidth), Mathf.Max(.1f, meleeHeight),
        Mathf.Max(.1f, part.Stats.GetStat(StatType.Range) * metresPerGolem));

    public float StrikeInterval(Part part) => Mathf.Min(Mathf.Max(.01f, strikeSpacing), Mathf.Max(.01f, part.Stats.ShotInterval) * .49f);
}
