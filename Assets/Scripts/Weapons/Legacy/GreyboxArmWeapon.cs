using UnityEngine;

// LEGACY - replaced by weapon modules (ShotgunPattern, SpreadProfile, HookPull, MeleeHitboxProfile,
// Lifesteal) and Part.keepAuthoredStats. It has no runtime behaviour any more and only keeps the old
// serialized values so prefabs/scenes from older branches can be converted with
// Tools > Lithomachia > Migrate Legacy Greybox Weapons. Delete once no branch still uses it.
[AddComponentMenu("")]
[DisallowMultipleComponent, RequireComponent(typeof(Part))]
public sealed class GreyboxArmWeapon : MonoBehaviour
{
    public enum Weapon { Minigun = 5, Hook, Hammer, Spear, Shotgun, Supersword, Scythe, PunchyArm, MetalBlades }
    public Weapon weapon;
    public bool keepAuthoredStats;
    [Header("Shotgun (damage is shared equally between pellets)")]
    [Min(1)] public int pellets = 6;
    [Range(0, 30)] public float pelletSpreadAngle = 8;
    [Header("Melee greybox dimensions (world metres)")]
    [Min(.1f)] public float meleeWidth = 2;
    [Min(.1f)] public float meleeHeight = 3;
    [Header("Scythe")]
    [Range(0, 1)] public float lifesteal = .1f;
    [Header("Punchy Arm")]
    [Range(.05f, .49f)] public float punchSpacing = .2f;
    [Header("Hook")]
    [Min(.1f)] public float pullSpeed = 24;
    [Min(.1f)] public float pullStoppingDistance = 2;
    [Min(.1f)] public float pullTimeout = 2;

#if UNITY_EDITOR
    void Awake() => Debug.LogWarning($"{name} still uses the legacy GreyboxArmWeapon component. Run Tools > Lithomachia > Migrate Legacy Greybox Weapons.", this);
#endif
}
