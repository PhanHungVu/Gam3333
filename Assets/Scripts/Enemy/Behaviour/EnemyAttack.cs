using System.Collections.Generic;
using UnityEngine;

// One weapon this enemy carries, with its own tuning. The multipliers scale the weapon part's
// PartData (the same data the player uses), so the part stays the source of every number.
[System.Serializable]
public sealed class EnemyWeapon
{
    public MechWeaponAnimator weapon;
    [Tooltip("Multiplies the part's Damage.")]
    [Min(0f)] public float damageMultiplier = 1f;
    [Tooltip("Multiplies the part's attack interval. Melee fills this time with its swing; higher means slower attacks.")]
    [Min(0.01f)] public float cooldownMultiplier = 1f;
    [Tooltip("Multiplies the part's Projectile Speed, so shots can be dodged.")]
    [Min(0.01f)] public float projectileSpeedMultiplier = 1f;
}

// AI chooses when to attack; the animation clock determines its hit/release window.
// What each attack does comes from the weapon part's PartData: its subtype (Melee / Projectile /
// Splash), damage, fire rate, projectile and splash, scaled by that weapon's multipliers. Enemies
// never reload: they attack once per 1 / Fire Rate (x Cooldown Multiplier) with unlimited ammo.
// Enemies never run out of ammo. Each weapon only attacks when the target is within its reach
// (melee: its hit box; ranged: as far as its shot still does damage).
// Taking turns (default): one weapon attacks at a time. Melee fills its interval with the swing;
// ranged weapons can finish firing before their interval expires.
// Independent Weapons: every weapon runs on its own timer and fires whenever it is ready.
[RequireComponent(typeof(EnemyAgent), typeof(CombatHealth))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(110)]
public sealed class EnemyAttack : MonoBehaviour, IWeaponCarrier
{
    // One attack in progress (or cooling down). Taking turns uses a single lane; independent
    // weapons use one lane per weapon.
    sealed class Lane
    {
        public EnemyWeapon entry;
        public CombatHealth target;
        public Vector3 aim;
        public Quaternion strikeRotation;
        public float age, remaining, duration;
        public bool attacking, released;
        public void Clear() { attacking = released = false; target = null; }
    }

    [SerializeField] EnemyWeapon[] weapons = new EnemyWeapon[0];
    [Tooltip("Off: weapons take turns, one attack then that weapon's cooldown. On: every weapon has its own timer and fires whenever ready and in reach, even while walking in.")]
    [SerializeField] bool independentWeapons;
    [Tooltip("Behavior Graph requests attacks; animation, hit release and cooldown still run here. Disables automatic attack requests.")]
    [SerializeField] bool externalRequests;
    public bool ExternalRequests => externalRequests;
    [Tooltip("Type 1 throwing-axe variant uses the common overhead contact attack instead of throwing a projectile.")]
    [SerializeField] bool forceOverheadMelee;
    [SerializeField] bool respectAttackRangeAtRelease;
    [SerializeField, Range(0, 20)] float aimSpreadDegrees;
    public bool IsTelegraphing => PendingLane() != null;
    public float AttackDuration => IsAttacking ? ActiveDuration() : DurationOf(Weapon);
    public Vector3 CommittedAim => PendingLane() != null ? PendingLane().aim : transform.position + transform.forward;
    public float TelegraphProgress => PendingLane() != null ? Mathf.Clamp01(PendingLane().age / Mathf.Max(0.01f, PendingLane().duration * releaseFrame)) : 0;
    public bool CurrentAttackIsMelee => forceOverheadMelee || (PartOf(Weapon) != null && PartOf(Weapon).Stats.subtype == PartSubtype.Melee);
    float DurationOf(MechWeaponAnimator weapon)
    {
        var part = PartOf(weapon);
        return forceOverheadMelee || HasStats(part) && part.Stats.subtype == PartSubtype.Melee ? CooldownOf(weapon) : fireDuration;
    }
    float ActiveDuration()
    {
        if (!independentWeapons) return turnLane.duration;
        foreach (var lane in weaponLanes) if (lane.attacking && lane.entry.weapon == Weapon) return lane.duration;
        return DurationOf(Weapon);
    }
    Lane PendingLane()
    {
        if (!independentWeapons) return turnLane.attacking && !turnLane.released ? turnLane : null;
        foreach (var lane in weaponLanes) if (lane.attacking && !lane.released) return lane;
        return null;
    }
    MechWeaponAnimator activeWeapon;
    int nextWeapon;
    [Tooltip("Fallback shot origin when a weapon part has no muzzle marker.")]
    [SerializeField] Transform muzzle;
    [Tooltip("Gives metres per golem for weapon Range. Left empty, 4 metres per golem is used, as in MechCombat.")]
    [SerializeField] MechRulesConfig rulesConfig;
    [Header("Attack timing")]
    [SerializeField, Min(0.01f)] float fireDuration = 0.7f;
    [SerializeField, Range(0f, 1f)] float releaseFrame = 0.6f;
    [SerializeField, Range(0f, 180f)] float facingAngle = 70f;
    [Tooltip("Melee only: how far above or below the target can be. Ranged weapons shoot at any height.")]
    [SerializeField, Min(0f)] float verticalReach = 2.5f;
    [Header("Melee box")]
    [Tooltip("Same shape as the player's melee box; its depth scales with the weapon's Range.")]
    [SerializeField] Vector3 meleeCenter = new Vector3(0f, 0f, 2.75f);
    [SerializeField] Vector3 meleeSize = new Vector3(5f, 3.5f, 5.5f);
    [Tooltip("Height above the enemy's root that walls are checked from.")]
    [SerializeField, Min(0f)] float meleeWallHeight = 0.5f;
    [Header("Shots")]
    [Tooltip("Used only for weapon parts without their own projectile model.")]
    [SerializeField] Material projectileMaterial;
    [SerializeField] LayerMask hitLayers = ~0;
    EnemyAgent agent;
    CombatHealth self;
    readonly CombatBlast blast = new CombatBlast();
    RaycastHit[] firingLineHits = new RaycastHit[16];
    readonly Lane turnLane = new Lane();
    Lane[] weaponLanes = new Lane[0];
    MechWeaponAnimator[] animators = new MechWeaponAnimator[0];
    float stationaryAge;

    public MechWeaponAnimator Weapon => activeWeapon != null ? activeWeapon : animators.Length > 0 ? animators[0] : null;
    public bool OwnsWeapon(MechWeaponAnimator driver) => System.Array.IndexOf(Animators(), driver) >= 0;
    public IReadOnlyList<MechWeaponAnimator> Weapons => Animators();
    public bool NeutralReady => stationaryAge >= 3f && !IsAttacking;
    public bool IsAttacking
    {
        get
        {
            if (!independentWeapons) return turnLane.attacking;
            foreach (var lane in weaponLanes) if (lane.attacking) return true;
            return false;
        }
    }
    public float CooldownRemaining
    {
        get
        {
            if (!independentWeapons) return turnLane.remaining;
            float least = float.PositiveInfinity;
            foreach (var lane in weaponLanes) least = Mathf.Min(least, lane.remaining);
            return float.IsPositiveInfinity(least) ? 0f : least;
        }
    }
    public int Releases { get; private set; }
    float MetresPerGolem => rulesConfig != null ? rulesConfig.metresPerGolem : 4f;

    static Part PartOf(MechWeaponAnimator weapon) => weapon != null ? weapon.GetComponent<Part>() : null;
    static bool HasStats(Part part) => part != null && part.Stats != null;

    // Weapon animators, built from the entries (kept fresh in the editor, where entries change).
    MechWeaponAnimator[] Animators()
    {
        if (animators.Length != weapons.Length || !Application.isPlaying)
        {
            animators = new MechWeaponAnimator[weapons.Length];
            for (int i = 0; i < weapons.Length; i++) animators[i] = weapons[i] != null ? weapons[i].weapon : null;
        }
        return animators;
    }

    EnemyWeapon EntryOf(MechWeaponAnimator weapon)
    {
        foreach (var entry in weapons) if (entry != null && entry.weapon == weapon) return entry;
        return null;
    }

    // This enemy's damage and time between attacks with a given weapon: its PartData scaled by that weapon's multipliers.
    public float DamageOf(MechWeaponAnimator weapon)
    {
        var entry = EntryOf(weapon); var part = PartOf(weapon);
        return entry != null && HasStats(part) ? Mathf.Max(0f, part.Stats.GetStat(StatType.Damage)) * entry.damageMultiplier : 0f;
    }
    public float CooldownOf(MechWeaponAnimator weapon)
    {
        var entry = EntryOf(weapon); var part = PartOf(weapon);
        float interval = HasStats(part) ? part.Stats.ShotInterval : 1f;
        return Mathf.Max(0.01f, interval * (entry != null ? entry.cooldownMultiplier : 1f));
    }

    // How far a weapon can hit from: the front of its melee box, or as far as its shot still deals damage.
    public float ReachOf(MechWeaponAnimator weapon)
    {
        var part = PartOf(weapon);
        if (!HasStats(part)) return 0f;
        var stats = part.Stats;
        if (forceOverheadMelee || stats.subtype == PartSubtype.Melee)
            return (meleeCenter.z + meleeSize.z * 0.5f) * MeleeHitbox.BoxScale(transform.lossyScale, part, MetresPerGolem).z;
        return stats.GetStat(StatType.Range) * MetresPerGolem;
    }

    void Awake()
    {
        agent = GetComponent<EnemyAgent>(); self = GetComponent<CombatHealth>();
        EnsureLanes();
        Animators();
    }
    void OnEnable()
    {
        // Child weapon OnEnable can precede this owner during prefab instantiation.
        foreach (var weapon in Animators()) if (weapon != null) weapon.RefreshEquipment();
    }
    void OnDisable()
    {
        turnLane.Clear();
        foreach (var lane in weaponLanes) lane.Clear();
        stationaryAge = 0f;
        foreach (var weapon in Animators()) if (weapon != null) weapon.RefreshEquipment();
    }
    // One lane per weapon for independent firing, matching the Weapons list.
    void EnsureLanes()
    {
        if (weaponLanes.Length == weapons.Length) return;
        weaponLanes = new Lane[weapons.Length];
        for (int i = 0; i < weapons.Length; i++) weaponLanes[i] = new Lane();
    }

    // A fresh entry added in the Inspector starts with every dial at 1 rather than 0.
    void OnValidate()
    {
        foreach (var entry in weapons)
            if (entry != null && entry.damageMultiplier == 0f && entry.cooldownMultiplier == 0f && entry.projectileSpeedMultiplier == 0f)
                entry.damageMultiplier = entry.cooldownMultiplier = entry.projectileSpeedMultiplier = 1f;
    }
#if UNITY_EDITOR
    // Right-click the component -> "Fill From Equipped Parts": lists every equipped weapon part under
    // this enemy, once each. Weapons already listed keep their dials; new ones start at 1.
    [ContextMenu("Fill From Equipped Parts")]
    void FillFromEquippedParts()
    {
        var filled = new List<EnemyWeapon>();
        foreach (var weapon in GetComponentsInChildren<MechWeaponAnimator>(true))
        {
            var part = PartOf(weapon);
            if (!HasStats(part) || !part.isEquipped || part.Stats.subtype == PartSubtype.None) continue;
            filled.Add(EntryOf(weapon) ?? new EnemyWeapon { weapon = weapon });
        }
        if (filled.Count == 0) { Debug.LogWarning("No equipped weapon parts found under this enemy.", this); return; }
        UnityEditor.Undo.RecordObject(this, "Fill From Equipped Parts");
        weapons = filled.ToArray();
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
    void LateUpdate() => Tick(Time.deltaTime);

    public void Tick(float deltaTime)
    {
        if (!isActiveAndEnabled || self.IsDead || deltaTime <= 0f || CombatHitStop.IsFrozen(transform)) return;
        stationaryAge = !IsAttacking && agent.Velocity.sqrMagnitude < 0.0025f ? stationaryAge + deltaTime : 0f;
        if (!independentWeapons)
        {
            Advance(turnLane, deltaTime);
            if (!externalRequests && !turnLane.attacking && agent.InAttackRange) TryAttack();
            return;
        }
        EnsureLanes();
        foreach (var lane in weaponLanes) Advance(lane, deltaTime);
        if (!externalRequests) TryAttack();
    }

    // Cancels unreleased damage without resetting cooldown or a launched projectile.
    public void CancelPendingAttack()
    {
        turnLane.Clear();
        foreach (var lane in weaponLanes) lane.Clear();
    }

    public bool TargetInReach()
    {
        if (!isActiveAndEnabled || self.IsDead || agent.Target == null) return false;
        var targetHealth = agent.Target.GetComponentInParent<CombatHealth>();
        if (targetHealth == null || targetHealth.IsDead || !targetHealth.isActiveAndEnabled) return false;
        foreach (var entry in weapons)
        {
            var part = entry != null ? PartOf(entry.weapon) : null;
            if (!HasStats(part)) continue;
            bool melee = forceOverheadMelee || part.Stats.subtype == PartSubtype.Melee;
            if (CanReach(targetHealth.transform, ReachOf(entry.weapon), agent.AttackRange, melee)
                && ClearPath(targetHealth, AimPoint(targetHealth), melee)) return true;
        }
        return false;
    }

    // Counts down a lane's cooldown and plays out its attack: the hit lands at the release frame.
    void Advance(Lane lane, float deltaTime)
    {
        lane.remaining = Mathf.Max(0f, lane.remaining - deltaTime);
        if (!lane.attacking) return;
        // A lost/dead target cancels the pending hit. A launched shot continues travelling.
        if (lane.target == null || !lane.target.isActiveAndEnabled || lane.target.IsDead) { lane.Clear(); return; }
        lane.age += deltaTime;
        if (!lane.released && lane.age >= lane.duration * releaseFrame)
        {
            lane.released = true;
            Releases++;
            var part = PartOf(lane.entry.weapon);
            var subtype = HasStats(part) ? part.Stats.subtype : PartSubtype.None;
            if (forceOverheadMelee || subtype == PartSubtype.Melee)
            {
                if ((!respectAttackRangeAtRelease || CanReach(lane.target.transform, ReachOf(lane.entry.weapon), agent.AttackRange, true))
                    && ClearPath(lane.target, AimPoint(lane.target), true)) StrikeMelee(part, lane);
            }
            else if (subtype == PartSubtype.Projectile || subtype == PartSubtype.Splash) FireRanged(part, lane);
        }
        if (lane.age >= lane.duration) lane.Clear();
    }

    // Taking turns: starts the next weapon in order that can reach the target. Independent: starts
    // every ready weapon that can. Returns whether any attack started.
    public bool TryAttack()
    {
        if (!isActiveAndEnabled || self.IsDead || agent.Target == null || CombatHitStop.BlocksNewActions(transform)) return false;
        var target = agent.Target.GetComponentInParent<CombatHealth>();
        if (target == null || target == self || target.IsDead || !target.isActiveAndEnabled) return false;

        if (!independentWeapons)
        {
            if (turnLane.attacking || turnLane.remaining > 0f) return false;
            for (int step = 0; step < weapons.Length; step++)
            {
                int index = (nextWeapon + step) % weapons.Length;
                // Never further than the enemy's own Attack Range when taking turns.
                if (!TryStart(turnLane, weapons[index], target, agent.AttackRange)) continue;
                nextWeapon = index + 1;
                return true;
            }
            return false;
        }

        EnsureLanes();
        bool started = false;
        for (int i = 0; i < weapons.Length; i++)
        {
            var lane = weaponLanes[i];
            if (!lane.attacking && lane.remaining <= 0f && TryStart(lane, weapons[i], target, float.PositiveInfinity)) started = true;
        }
        return started;
    }

    bool TryStart(Lane lane, EnemyWeapon entry, CombatHealth target, float rangeCap)
    {
        var weapon = entry != null ? entry.weapon : null;
        var part = PartOf(weapon);
        if (!HasStats(part)) return false;
        bool melee = forceOverheadMelee || part.Stats.subtype == PartSubtype.Melee;
        if (!CanReach(target.transform, ReachOf(weapon), rangeCap, melee)) return false;
        // Melee only cares about walls; ranged also won't shoot into the back of another body.
        if (!ClearPath(target, AimPoint(target), melee)) return false;
        float cooldown = CooldownOf(weapon);
        float duration = melee ? cooldown : fireDuration;
        if (!weapon.PlayAttack(cooldown, duration)) return false;
        activeWeapon = weapon;
        lane.entry = entry;
        lane.target = target;
        lane.aim = AimPoint(target); // Ranged shots aim once; projectiles never home.
        if (!melee && aimSpreadDegrees > 0)
        {
            Vector3 origin = part.muzzle != null ? part.muzzle.position : transform.position + Vector3.up * 0.5f;
            Vector3 ray = lane.aim - origin; Vector3 forward = ray.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            if (right.sqrMagnitude < 0.1f) right = transform.right;
            Vector3 up = Vector3.Cross(forward, right).normalized;
            Vector2 spread = UnityEngine.Random.insideUnitCircle * Mathf.Tan(aimSpreadDegrees * Mathf.Deg2Rad);
            lane.aim += (right * spread.x + up * spread.y) * ray.magnitude;
        }
        lane.strikeRotation = transform.rotation; // Melee strikes where the swing began, so side-steps dodge it.
        lane.age = stationaryAge = 0f;
        lane.duration = duration;
        lane.remaining = cooldown;
        lane.attacking = true; lane.released = false;
        return true;
    }

    // Melee: within reach on the flat and no more than Vertical Reach above or below.
    // Ranged: within the weapon's reach in a straight line (3D), at any height - slopes and plateaus
    // don't stop a shot. Both: no further than rangeCap on the flat (the enemy's Attack Range when taking
    // turns), and facing the target on the flat. Line of sight is checked separately (ClearPath).
    bool CanReach(Transform target, float reach, float rangeCap, bool melee)
    {
        var offset = target.position - transform.position;
        if (melee && Mathf.Abs(offset.y) > verticalReach) return false;
        var flat = new Vector3(offset.x, 0f, offset.z);
        float distance = melee ? flat.magnitude : offset.magnitude;
        return distance <= reach + 0.5f && flat.magnitude <= rangeCap + 0.5f
            && (flat.sqrMagnitude < 0.001f || Vector3.Angle(transform.forward, flat) <= facingAngle);
    }

    static Vector3 AimPoint(CombatHealth health)
    {
        var collider = health.GetComponent<Collider>();
        return collider != null ? collider.bounds.center : health.transform.position + Vector3.up * 0.5f;
    }
    // Line from this enemy to the target's centre. With wallsOnly, bodies with health (other enemies)
    // don't count as blocking - only walls and props do. Checked to the centre, not the target's
    // nearest collider, so a part poking through a thin wall can't be hit through it.
    bool ClearPath(CombatHealth target, Vector3 point, bool wallsOnly)
        => ClearPathFrom(transform.position, target, point, wallsOnly);

    // Position planning uses precisely the same firing-line rules as TryAttack.
    public bool HasClearRangedPathFrom(Vector3 position)
    {
        if (agent == null) return false;
        var target = agent.Target != null ? agent.Target.GetComponentInParent<CombatHealth>() : null;
        return target != null && target.isActiveAndEnabled && !target.IsDead
            && ClearPathFrom(position, target, AimPoint(target), false);
    }
    bool ClearPathFrom(Vector3 position, CombatHealth target, Vector3 point, bool wallsOnly)
    {
        var origin = position + Vector3.up * meleeWallHeight;
        var offset = point - origin;
        int count;
        while ((count = Physics.RaycastNonAlloc(origin, offset.normalized, firingLineHits, offset.magnitude,
            hitLayers & CombatRagdoll.QueryMask, QueryTriggerInteraction.Ignore)) == firingLineHits.Length)
            System.Array.Resize(ref firingLineHits, firingLineHits.Length * 2);
        bool clear = true;
        for (int i = 0; i < count; i++)
        {
            var hit = firingLineHits[i];
            if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(target.transform)) continue;
            if (wallsOnly && hit.collider.GetComponentInParent<CombatHealth>() != null) continue;
            clear = false; break;
        }
        System.Array.Clear(firingLineHits, 0, count);
        return clear;
    }
    // Same hit as the player's melee: a box in front, depth scaled by the part's Range, resolved by
    // CombatBlast. Walls block it (see ClearPath); other bodies don't, and teams stop it hurting other enemies.
    void StrikeMelee(Part part, Lane lane)
    {
        // This is the active strike, after release-time range/wall checks. A
        // legitimate swing may miss; a cancelled/blocked windup never plays it.
        lane.entry.weapon.PlayAttackSound();
        Vector3 scale = MeleeHitbox.BoxScale(transform.lossyScale, part, MetresPerGolem);
        Vector3 center = transform.position + lane.strikeRotation * Vector3.Scale(meleeCenter, scale);
        blast.ResolveBox(center, Vector3.Scale(meleeSize, scale) * 0.5f, lane.strikeRotation, DamageOf(lane.entry.weapon),
            transform, hitLayers, transform.position + Vector3.up * meleeWallHeight, source: part);
    }

    // Same shot as the player's: the part's projectile, size, colour and splash, through RangedAttack.
    void FireRanged(Part part, Lane lane)
    {
        var marker = part.muzzle != null ? part.muzzle : muzzle;
        var position = marker != null ? marker.position : transform.position + Vector3.up * 0.5f + transform.forward;
        var stats = part.Stats;
        // Full damage all the way; the shot flies its weapon's Range, or at least twice the enemy's Attack Range.
        float range = Mathf.Max(Mathf.Max(0.01f, stats.GetStat(StatType.Range) * MetresPerGolem), agent.AttackRange * 2f);
        var projectile = RangedAttack.Fire(part, transform, position, lane.aim, transform.forward, range,
            hitLayers, projectileMaterial, null, lane.entry.damageMultiplier, lane.entry.projectileSpeedMultiplier);
        if (projectile != null) lane.entry.weapon.PlayAttackSound();
    }
}
