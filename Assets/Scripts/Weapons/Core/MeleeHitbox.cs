using UnityEngine;

// Melee hit box rules shared by every wielder (player swings and enemy strikes).
public static class MeleeHitbox
{
    // The box follows the body's scale, and its depth follows the part's Range (golem lengths),
    // so a longer weapon reaches further for everyone. The authored box assumes 4 m per golem.
    public static Vector3 BoxScale(Vector3 lossyScale, Part part, float metresPerGolem)
    {
        float reachScale = part != null && part.Stats != null
            ? Mathf.Max(0.01f, part.Stats.GetStat(StatType.Range) * metresPerGolem / 4f) : 1f;
        return new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z) * reachScale);
    }
}
