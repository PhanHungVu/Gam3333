using UnityEngine;

// When a shot from this weapon lands on scenery or an enemy, it reels the wielder to the contact.
// The wielder decides how to move (IHookPullReceiver); friendly bodies never pull.
[AddComponentMenu("Weapons/Ranged/Hook Pull")]
public sealed class HookPull : WeaponModule, IProjectileImpactHandler
{
    [Min(.1f)] public float pullSpeed = 24;
    [Min(.1f)] public float pullStoppingDistance = 2;
    [Min(.1f)] public float pullTimeout = 2;

    public void OnProjectileImpact(IWeaponUser user, MechProjectileImpact impact)
    {
        if (!GameplayGate.Alive(user) || !user.isActiveAndEnabled || impact.HitCollider == null) return;
        var part = Part;
        if (!part.isActiveAndEnabled || !part.isEquipped || part.EquippedBy == null || part.EquippedBy.transform != user.transform) return;
        var health = impact.HitCollider.GetComponentInParent<CombatHealth>();
        if (health != null && !CombatTeams.CanDamage(CombatTeams.Of(user.transform), health.Team)) return;
        if (user.transform.TryGetComponent<IHookPullReceiver>(out var receiver))
            receiver.BeginHookPull(impact.ContactPoint, pullSpeed, pullStoppingDistance, pullTimeout, part);
    }
}
