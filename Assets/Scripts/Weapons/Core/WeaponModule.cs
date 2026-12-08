using System.Collections.Generic;
using UnityEngine;

// Base for the optional behaviour components that turn a Part into a specific weapon.
// A module holds only its own tuning; stats (damage, fire rate, range, ammo) stay in PartData.
[RequireComponent(typeof(Part))]
public abstract class WeaponModule : MonoBehaviour
{
    Part part;
    public Part Part => part != null ? part : part = GetComponent<Part>();

    // Equipped by this wielder, inside its hierarchy, and both are live.
    protected bool IsEquippedBy(IWeaponUser user)
    {
        var owner = Part;
        return owner != null && owner.isEquipped && owner.EquippedBy != null && GameplayGate.Alive(user) && user.isActiveAndEnabled
            && owner.EquippedBy.gameObject == user.transform.gameObject && owner.transform.IsChildOf(user.transform);
    }

    protected static float Damage(Part part, IWeaponUser user)
        => Mathf.Max(0f, part.Stats.GetStat(StatType.Damage)) * user.DamageMultiplier;
}

// Finds the enabled modules on a weapon part. Disabled modules are ignored, so a module can be
// switched off in the Inspector to compare a weapon with and without it.
public static class WeaponModules
{
    public static T Find<T>(Part part) where T : class
    {
        if (part == null) return null;
        foreach (var candidate in part.GetComponents<T>())
            if (!(candidate is Behaviour behaviour) || behaviour.isActiveAndEnabled) return candidate;
        return null;
    }

    public static void FindAll<T>(Part part, List<T> results) where T : class
    {
        results.Clear();
        if (part == null) return;
        foreach (var candidate in part.GetComponents<T>())
            if (!(candidate is Behaviour behaviour) || behaviour.isActiveAndEnabled) results.Add(candidate);
    }
}
