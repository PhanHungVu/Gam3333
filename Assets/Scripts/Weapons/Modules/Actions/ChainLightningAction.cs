using UnityEngine;

// Arcs lightning to the nearest enemy in Range, then jumps to further enemies within Chain
// Distance, hitting each once. Uses ammunition and keeps firing while the button is held.
[AddComponentMenu("Weapons/Actions/Chain Lightning")]
public sealed class ChainLightningAction : WeaponActionModule
{
    [Header("Tesla")]
    [Min(.1f)] public float chainDistance = 4;
    [Range(1, 32)] public int maximumChainTargets = 5;
    [Min(.01f)] public float lightningSeconds = .15f;

    readonly LineRenderer[] lightning = new LineRenderer[32];
    readonly Vector3[] nodes = new Vector3[33];

    public override bool RepeatsWhileHeld => true;
    protected override bool UsesAmmunition => true;
    protected override bool RetriggersWhileActive => true;
    protected override bool NeedsTarget => true;

    protected override void Begin(Collider target)
    {
        // Visual duration must not throttle gameplay. Reuse lines for the latest
        // pulse and hide any extra links left by a longer preceding chain.
        HideLinks();
        nodes[0] = Part.muzzle != null ? Part.muzzle.position : Origin;
        int count = 0;
        while (target != null && count < Mathf.Clamp(maximumChainTargets, 1, 32))
        {
            var health = target.GetComponentInParent<CombatHealth>();
            if (health == null || !Victims.Add(health)) break;
            Vector3 point = target.bounds.center;
            var result = User.Blast.Resolve(point, 0, StrikeDamage, 0, User.transform, User.HitLayers, target, nodes[count]);
            if (result.Hits == 0) break; // No visual arc to an undamaged/blocked target.
            LastHitCount += result.Hits;
            nodes[++count] = point;
            target = User.Blast.FindEnemy(point, chainDistance, User.transform, User.HitLayers,
                excluded: Victims, requireCenterWithinRange: true);
        }
        for (int i = 0; i < count; i++)
        {
            if (lightning[i] == null) lightning[i] = Line("Tesla link " + (i + 1), new Color(.6f, .85f, 1), .06f);
            lightning[i].positionCount = 2; lightning[i].SetPosition(0, nodes[i]); lightning[i].SetPosition(1, nodes[i + 1]); lightning[i].enabled = true;
        }
        SetActiveFor(Mathf.Max(.01f, lightningSeconds));
    }

    protected override void End() => HideLinks();

    void HideLinks()
    {
        foreach (var link in lightning) if (link != null) link.enabled = false;
    }
}
