using UnityEngine;

// LEGACY - replaced by weapon modules (ShieldAction, RingSweepAction, TentacleStrikeAction,
// ChainLightningAction, ArcTrajectory, SalvoPattern) and Part.keepAuthoredStats. It has no runtime
// behaviour any more and only keeps the old serialized values so prefabs/scenes from older branches
// can be converted with Tools > Lithomachia > Migrate Legacy Greybox Weapons. Delete once no branch uses it.
[AddComponentMenu("")]
[DisallowMultipleComponent, RequireComponent(typeof(Part))]
public sealed class GreyboxShoulderWeapon : MonoBehaviour
{
    public enum Weapon { Shield = 3, GiantRock, FishingLine, Mortar, Katyusha, Tentacles, TeslaCoil }
    public Weapon weapon;
    public bool keepAuthoredStats;
    [Header("Shield")]
    [Min(.01f)] public float blockDuration = .5f;
    public bool blockAllDirections = true;
    [Range(1, 180)] public float frontalHalfAngle = 90;
    [Header("Rock ring")]
    [Min(.1f)] public float ringRangeScale = 1;
    [Min(.1f)] public float ringThicknessScale = 1;
    [Min(.05f)] public float ringSweepSeconds = .8f;
    [Min(.1f)] public float ringHalfHeight = 1.5f;
    [Header("Mortar")]
    [Min(.1f)] public float mortarGravity = 25;
    [Min(.05f)] public float mortarMinimumFlight = .55f;
    [Header("Tentacle")]
    [Min(.1f)] public float tentacleWidth = 1.25f;
    [Min(.1f)] public float tentacleHeight = 3;
    [Min(.05f)] public float tentacleSeconds = .25f;
    [Header("Katyusha salvo")]
    [Range(0, 45)] public float salvoFanAngle = 8;
    [Range(0, 1)] public float salvoLaunchSpacing = .3f;
    [Header("Tesla")]
    [Min(.1f)] public float chainDistance = 4;
    [Range(1, 32)] public int maximumChainTargets = 5;
    [Min(.01f)] public float lightningSeconds = .15f;
    [Header("Primitive presentation")]
    public Material debugMaterial;
    public Transform shieldVisual, rockVisual, tentacleVisual;
    public LineRenderer rope;

#if UNITY_EDITOR
    void Awake() => Debug.LogWarning($"{name} still uses the legacy GreyboxShoulderWeapon component. Run Tools > Lithomachia > Migrate Legacy Greybox Weapons.", this);
#endif
}
