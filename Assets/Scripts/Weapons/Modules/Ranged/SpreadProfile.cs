using UnityEngine;

// Overrides how much of the crosshair circle this weapon's shots may stray into.
// The minigun uses half the crosshair radius at maximum range instead of the default quarter.
[AddComponentMenu("Weapons/Ranged/Spread Profile")]
public sealed class SpreadProfile : WeaponModule, ISpreadProfile
{
    [Tooltip("Maximum shot-spread radius relative to the crosshair circle, tightening up close as usual.")]
    [Range(0f, 1f)] public float shotRadiusFraction = .5f;

    public float ExtraSpreadAngle => 0f;
    public bool CenterUsesHeadSpreadOnly => false;
    public float? ShotRadiusFraction => Mathf.Clamp01(shotRadiusFraction);
}
