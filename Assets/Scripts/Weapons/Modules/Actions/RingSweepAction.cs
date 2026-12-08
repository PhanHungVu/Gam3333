using UnityEngine;

// Swings a giant rock on a rope in a full circle. The Range stat is the outer radius and the Splash
// Radius stat the band thickness; each enemy in the band is hit once per sweep.
[AddComponentMenu("Weapons/Actions/Ring Sweep")]
public sealed class RingSweepAction : WeaponActionModule
{
    [Header("Rock ring (Range is outer radius; AoE is band thickness)")]
    [Min(.1f)] public float ringRangeScale = 1;
    [Min(.1f)] public float ringThicknessScale = 1;
    [Min(.05f)] public float ringSweepSeconds = .8f;
    [Min(.1f)] public float ringHalfHeight = 1.5f;
    public Transform rockVisual;
    public LineRenderer rope;

    LineRenderer innerRing, outerRing;
    float swept;

    float OuterRadius => RangeMetres * Mathf.Max(.1f, ringRangeScale);
    float BandWidth => Mathf.Clamp(Part.Stats.GetStat(StatType.SplashRadius) * ringThicknessScale, .01f, OuterRadius);

    protected override void Begin(Collider target)
    {
        SetActiveFor(Mathf.Max(.05f, ringSweepSeconds)); swept = 0;
        Present();
    }

    protected override void Step(float dt)
    {
        float degrees = 360 * dt / Duration;
        var result = User.Blast.ResolveMeleeRing(Origin, OuterRadius, BandWidth, ringHalfHeight, swept, degrees, StrikeDamage,
            User.transform, User.HitLayers, Victims, Part);
        LastHitCount += result.Hits; swept += degrees;
    }

    protected override void Present()
    {
        float outer = OuterRadius, width = BandWidth;
        if (innerRing == null) innerRing = Line("Ring inner edge", new Color(1, .55f, .15f), .04f);
        if (outerRing == null) outerRing = Line("Ring outer edge", new Color(1, .55f, .15f), .04f);
        Circle(innerRing, outer - width); Circle(outerRing, outer);
        Vector3 radial = new Vector3(Mathf.Sin(swept * Mathf.Deg2Rad), 0, Mathf.Cos(swept * Mathf.Deg2Rad));
        Vector3 point = Origin + radial * (outer - width * .5f);
        if (rockVisual != null) { rockVisual.gameObject.SetActive(true); rockVisual.position = point; }
        if (rope != null) { rope.enabled = true; rope.positionCount = 2; rope.SetPosition(0, Part.muzzle != null ? Part.muzzle.position : Origin); rope.SetPosition(1, point); }
    }

    void Circle(LineRenderer line, float radius)
    {
        line.enabled = true; line.loop = true; line.positionCount = 64;
        for (int i = 0; i < 64; i++) { float angle = i * Mathf.PI * 2 / 64; line.SetPosition(i, Origin + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius); }
    }

    protected override void End()
    {
        if (rockVisual != null) rockVisual.gameObject.SetActive(false);
        if (rope != null) rope.enabled = false;
        if (innerRing != null) innerRing.enabled = false;
        if (outerRing != null) outerRing.enabled = false;
    }
}
