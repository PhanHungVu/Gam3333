using UnityEngine;

// Lashes a tentacle at the nearest enemy in Range (the locked target first): one box strike along
// the line to the target, then a short extend-and-retract visual.
[AddComponentMenu("Weapons/Actions/Tentacle Strike")]
public sealed class TentacleStrikeAction : WeaponActionModule
{
    [Header("Tentacle")]
    [Min(.1f)] public float tentacleWidth = 1.25f;
    [Min(.1f)] public float tentacleHeight = 3;
    [Min(.05f)] public float tentacleSeconds = .25f;
    public Transform tentacleVisual;

    Vector3 tentacleCenter, tentacleSize;
    Quaternion tentacleRotation;

    protected override bool NeedsTarget => true;

    protected override void Begin(Collider target)
    {
        Vector3 direction = target.bounds.center - Origin;
        float length = Mathf.Min(RangeMetres, direction.magnitude + .5f);
        if (direction.sqrMagnitude < .0001f) direction = User.transform.forward;
        tentacleRotation = Quaternion.LookRotation(direction.normalized);
        tentacleCenter = Origin + direction.normalized * (length * .5f);
        tentacleSize = new Vector3(tentacleWidth, tentacleHeight, Mathf.Max(.1f, length));
        LastHitCount = User.Blast.ResolveBox(tentacleCenter, tentacleSize * .5f, tentacleRotation, StrikeDamage,
            User.transform, User.HitLayers, Origin, Victims, Part).Hits;
        SetActiveFor(Mathf.Max(.05f, tentacleSeconds));
        Present();
    }

    protected override void Present()
    {
        if (tentacleVisual == null) return;
        tentacleVisual.gameObject.SetActive(true);
        float progress = Mathf.Clamp01(1 - Remaining / Duration);
        float extension = Mathf.Max(.05f, progress < .4f ? progress / .4f : (1 - progress) / .6f);
        Vector3 back = tentacleCenter - tentacleRotation * Vector3.forward * tentacleSize.z * .5f;
        tentacleVisual.SetPositionAndRotation(back + tentacleRotation * Vector3.forward * tentacleSize.z * extension * .5f, tentacleRotation);
        SetWorldScale(tentacleVisual, new Vector3(.25f, .25f, tentacleSize.z * extension));
    }

    protected override void End()
    {
        if (tentacleVisual != null) tentacleVisual.gameObject.SetActive(false);
    }
}
