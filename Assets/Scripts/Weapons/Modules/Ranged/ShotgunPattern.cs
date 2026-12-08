using System.Collections.Generic;
using UnityEngine;

// Several pellets per shot that share one round's damage equally. The volley's centre scatters by
// head accuracy; each pellet then scatters inside its own fixed cone.
[AddComponentMenu("Weapons/Ranged/Shotgun Pattern")]
public sealed class ShotgunPattern : WeaponModule, IShotPattern, ISpreadProfile
{
    [Min(1)] public int pellets = 6;
    [Tooltip("Independent pellet cone half-angle in degrees, unaffected by head precision or distance tightening.")]
    [Range(0, 30)] public float pelletSpreadAngle = 8;

    public int PelletCount => Mathf.Clamp(pellets, 1, 32);
    public float ExtraSpreadAngle => Mathf.Clamp(pelletSpreadAngle, 0, 30);
    public bool CenterUsesHeadSpreadOnly => true;
    public float? ShotRadiusFraction => null;

    public void Plan(in ShotRequest request, List<PlannedShot> shots, out float damageShare, out int ammunitionCost)
    {
        int count = PelletCount;
        Vector3 center = request.Scatter(request.Center, request.SpreadAngle);
        for (int i = 0; i < count; i++)
            shots.Add(new PlannedShot(request.Muzzle,
                request.Muzzle + AccuracySpread.RandomConeDirection(center - request.Muzzle, ExtraSpreadAngle) * request.Range));
        damageShare = 1f / count;
        ammunitionCost = 1;
    }
}
