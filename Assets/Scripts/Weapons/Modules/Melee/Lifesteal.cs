using UnityEngine;

// Heals the wielder by a fraction of the damage this weapon actually deals to enemies.
[AddComponentMenu("Weapons/Melee/Lifesteal")]
public sealed class Lifesteal : WeaponModule, IDamageDealtHandler
{
    [Range(0, 1)] public float lifesteal = .1f;

    public void OnDamageDealt(IWeaponUser user, CombatHealth victim, float amount)
    {
        if (!GameplayGate.Alive(user) || victim == null || victim.Team != CombatTeam.Enemy || amount <= 0) return;
        var health = user.transform.GetComponent<CombatHealth>();
        if (health != null) health.Heal(amount * Mathf.Clamp01(lifesteal));
    }
}
