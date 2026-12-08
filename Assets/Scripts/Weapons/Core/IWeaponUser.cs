using System;
using UnityEngine;

// Whoever wields weapon parts and admits their attacks (the player's MechCombat today).
// Weapon modules only talk to this contract, so the same weapon works for any wielder.
public interface IWeaponUser
{
    Transform transform { get; }
    bool isActiveAndEnabled { get; }
    // Layers that weapon queries (shots, hit boxes, target searches) consider.
    LayerMask HitLayers { get; }
    // Shared hit resolution for this wielder.
    CombatBlast Blast { get; }
    // Multiplier on every weapon's damage right now (e.g. the torso's Damage Amp).
    float DamageMultiplier { get; }
    // Metres in one golem length; weapon Range stats are in golem lengths.
    float MetresPerGolem { get; }
    // The weapon's Range stat in metres.
    float RangeMetresOf(Part part);
    // The enemy the wielder is focused on (lock-on), if any. Target-seeking weapons prefer it.
    CombatHealth PreferredTarget { get; }
    // Announces an admitted attack. Animation, HUD and feedback listen to WeaponAttackStarted.
    void ReportAttackStarted(Part part);
    event Action<Part> WeaponAttackStarted;
}

// An AI wielder that drives its weapons' attack animations directly (EnemyAttack).
public interface IWeaponCarrier
{
    Transform transform { get; }
    bool isActiveAndEnabled { get; }
    bool OwnsWeapon(MechWeaponAnimator weapon);
    // The weapon currently attacking, or the first one.
    MechWeaponAnimator Weapon { get; }
    // True once the carrier has stood still long enough to play an idle.
    bool NeutralReady { get; }
}

// Chooses which of a wielder's equipped weapons plays its idle animation (the player's MechWeaponIdle).
public interface IWeaponIdleArbiter
{
    bool isActiveAndEnabled { get; }
    MechWeaponAnimator IdleWeapon { get; }
    void ResetWeaponIdle();
}

// A wielder that can be reeled toward a point (the player's movement, for the Hook).
public interface IHookPullReceiver
{
    bool BeginHookPull(Vector3 destination, float speed, float stoppingDistance, float timeout, Part source);
}
