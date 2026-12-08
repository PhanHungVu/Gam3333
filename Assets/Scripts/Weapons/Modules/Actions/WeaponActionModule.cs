using System.Collections.Generic;
using UnityEngine;

// Base for weapons that perform their own action instead of firing or swinging (shield, rock ring,
// tentacle, chain lightning). It owns the shared rules once: admission (cooldown, ammo, hitstop,
// target), damage from stats x the wielder's multiplier, a timed active phase that pauses with the
// wielder's hitstop, and cancelling when the part is dropped or the mission ends.
// Subclasses only describe what their action does.
[DefaultExecutionOrder(301)]
public abstract class WeaponActionModule : WeaponModule, IWeaponAction
{
    [Header("Primitive presentation")]
    public Material debugMaterial;

    protected IWeaponUser User { get; private set; }
    protected float Remaining { get; private set; }
    protected float Duration { get; private set; }
    protected float StrikeDamage { get; private set; }
    protected readonly HashSet<CombatHealth> Victims = new HashSet<CombatHealth>();

    public bool IsActive => Remaining > 0 && Equipped;
    public int LastHitCount { get; protected set; }
    public virtual bool RepeatsWhileHeld => false;

    // Spends a round per action (and reloads) rather than only starting the cooldown.
    protected virtual bool UsesAmmunition => false;
    // A new action may start while the previous one is still showing.
    protected virtual bool RetriggersWhileActive => false;
    // Needs an enemy within Range to start; Begin receives it.
    protected virtual bool NeedsTarget => false;
    // Keeps running while the wielder is in hitstop (a block must not lapse mid-pause).
    protected virtual bool RunsDuringHitStop => false;

    protected bool Equipped => IsEquippedBy(User);
    protected Vector3 Origin => User.transform.position + Vector3.up * .5f;
    protected float RangeMetres => User.RangeMetresOf(Part);

    public bool TryAttack(IWeaponUser user)
    {
        var part = Part;
        if (part == null || part.Stats == null || part.ReadyAt > Time.time || Remaining > 0 && !RetriggersWhileActive) return false;
        User = user;
        if (!Equipped || CombatHitStop.BlocksNewActions(user.transform)) return false;
        if (UsesAmmunition && part.RemainingAmmo <= 0) return false;
        Collider target = null;
        if (NeedsTarget)
        {
            target = user.Blast.FindEnemy(Origin, RangeMetres, user.transform, user.HitLayers, user.PreferredTarget);
            if (target == null) return false;
        }
        part.Consume(part.Stats.ShotInterval, UsesAmmunition, part.Stats.GetStat(StatType.Reload), part.Stats.MagazineSize);
        StrikeDamage = Damage(part, user);
        Victims.Clear(); LastHitCount = 0;
        user.ReportAttackStarted(part);
        Begin(target);
        return true;
    }

    // Starts the action. Call SetActiveFor to keep it running for a while.
    protected abstract void Begin(Collider target);
    // Gameplay for one slice of the active phase (dt never exceeds the remaining time).
    protected virtual void Step(float dt) { }
    // Visuals after each slice.
    protected virtual void Present() { }
    // Restores the idle state: visuals off, blockers removed.
    protected virtual void End() { }

    protected void SetActiveFor(float seconds) => Duration = Remaining = seconds;

    void Update() => Tick(Time.deltaTime);

    void Tick(float dt)
    {
        if (Remaining <= 0) return;
        if (!Equipped || GameplayGate.IsSceneLocked(gameObject.scene)) { Cancel(); return; }
        if (dt <= 0 || !RunsDuringHitStop && CombatHitStop.IsFrozen(User.transform)) return;
        float step = Mathf.Min(Remaining, dt);
        Step(step);
        Remaining = Mathf.Max(0, Remaining - step);
        if (Remaining < .00001f) Remaining = 0;
        Present();
        if (Remaining <= 0) Cancel();
    }

    public void Cancel()
    {
        Remaining = 0;
        End();
    }

    void OnDisable() => Cancel();
    void OnTransformParentChanged() { if (Remaining > 0 && !Equipped) Cancel(); }

    protected LineRenderer Line(string label, Color color, float width)
    {
        var line = new GameObject(label).AddComponent<LineRenderer>(); line.transform.SetParent(transform, false);
        line.useWorldSpace = true; line.sharedMaterial = debugMaterial;
        line.startWidth = line.endWidth = width; line.startColor = line.endColor = color;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false; return line;
    }

    protected static void SetWorldScale(Transform target, Vector3 scale)
    {
        Vector3 parent = target.parent != null ? target.parent.lossyScale : Vector3.one;
        target.localScale = new Vector3(scale.x / parent.x, scale.y / parent.y, scale.z / parent.z);
    }
}
