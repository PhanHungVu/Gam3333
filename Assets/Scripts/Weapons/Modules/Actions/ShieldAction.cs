using UnityEngine;

// Raises a shield that blocks incoming damage for a short window, from every direction or the front only.
[AddComponentMenu("Weapons/Actions/Shield")]
public sealed class ShieldAction : WeaponActionModule, ICombatDamageBlocker
{
    [Header("Shield")]
    [Min(.01f)] public float blockDuration = .5f;
    public bool blockAllDirections = true;
    [Range(1, 180)] public float frontalHalfAngle = 90;
    public Transform shieldVisual;

    CombatHealth defender;
    Vector3 shieldRestPosition;
    Quaternion shieldRestRotation;
    float shieldUntil;

    protected override bool RunsDuringHitStop => true;

    void Awake()
    {
        if (shieldVisual != null) { shieldRestPosition = shieldVisual.localPosition; shieldRestRotation = shieldVisual.localRotation; }
    }

    protected override void Begin(Collider target)
    {
        defender = User.transform.GetComponent<CombatHealth>();
        SetActiveFor(Mathf.Max(.01f, blockDuration)); shieldUntil = Time.time + Remaining;
        if (defender != null) defender.AddDamageBlocker(this);
        Present();
    }

    public bool BlocksDamage(float amount, Vector3? sourcePosition)
    {
        if (!IsActive || defender == null || defender.IsDead || Time.time >= shieldUntil) return false;
        if (blockAllDirections) return true;
        if (!sourcePosition.HasValue) return false;
        var incoming = Vector3.ProjectOnPlane(sourcePosition.Value - User.transform.position, Vector3.up);
        return incoming.sqrMagnitude < .0001f || Vector3.Angle(User.transform.forward, incoming) <= frontalHalfAngle;
    }

    protected override void Present()
    {
        if (shieldVisual != null && GameplayGate.Alive(User))
            shieldVisual.SetPositionAndRotation(User.transform.position + User.transform.forward * 2 + Vector3.up * 1.2f, User.transform.rotation);
    }

    protected override void End()
    {
        if (defender != null) defender.RemoveDamageBlocker(this);
        defender = null;
        if (shieldVisual != null) { shieldVisual.localPosition = shieldRestPosition; shieldVisual.localRotation = shieldRestRotation; }
    }
}
