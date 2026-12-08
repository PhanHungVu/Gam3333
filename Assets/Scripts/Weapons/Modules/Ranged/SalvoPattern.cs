using System.Collections.Generic;
using UnityEngine;

// Empties the loaded magazine in one admitted action: every rocket at full damage, launched from a
// two-row rack and fanned horizontally. The salvo's fan is separate from head accuracy.
[AddComponentMenu("Weapons/Ranged/Salvo Pattern")]
public sealed class SalvoPattern : WeaponModule, IShotPattern
{
    [Tooltip("Full horizontal fan angle. Intrinsic salvo spread is separate from head Accuracy.")]
    [Range(0, 45)] public float salvoFanAngle = 8;
    [Tooltip("Metres between the two-row rack's launch points. Zero stacks their origins for diagnostics.")]
    [Range(0, 1)] public float salvoLaunchSpacing = .3f;

    public void Plan(in ShotRequest request, List<PlannedShot> shots, out float damageShare, out int ammunitionCost)
    {
        var part = request.Part;
        int count = Mathf.Min(part.RemainingAmmo, part.MagazineRounds);
        damageShare = 1f;
        ammunitionCost = Mathf.Max(0, count);
        if (count <= 0) return;
        Vector3 center = request.Scatter(request.Center, request.SpreadAngle);
        for (int i = 0; i < count; i++)
        {
            Vector3 launch = LaunchPoint(request.Muzzle, center, i, count);
            shots.Add(new PlannedShot(launch, launch + AimPoint(request.Muzzle, center, i, count) - request.Muzzle));
        }
    }

    public Vector3 LaunchPoint(Vector3 muzzle, Vector3 center, int index, int count)
    {
        int columns = Mathf.Max(1, (count + 1) / 2), rows = count > 1 ? 2 : 1;
        var offset = new Vector3(index % columns - (columns - 1) * .5f, index / columns - (rows - 1) * .5f, 0);
        Vector3 direction = center - muzzle;
        return muzzle + Quaternion.LookRotation(direction.sqrMagnitude > .0001f ? direction : transform.forward)
            * (offset * Mathf.Max(0, salvoLaunchSpacing));
    }

    public Vector3 AimPoint(Vector3 muzzle, Vector3 center, int index, int count)
    {
        Vector3 direction = center - muzzle;
        if (direction.sqrMagnitude < .0001f) direction = transform.forward;
        float angle = count > 1 ? (index / (float)(count - 1) - .5f) * Mathf.Clamp(salvoFanAngle, 0, 45) : 0;
        return muzzle + Quaternion.AngleAxis(angle, Vector3.up) * direction;
    }
}
