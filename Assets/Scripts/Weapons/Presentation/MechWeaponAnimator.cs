using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Owns only the weapon's visual rig. Gameplay admits attacks and owns cooldown/ammo.
// It follows whoever wields the part: a weapon user (the player) announces attacks through
// IWeaponUser.WeaponAttackStarted; an AI carrier (IWeaponCarrier) calls PlayAttack itself.
[RequireComponent(typeof(Part))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(90)]
public sealed class MechWeaponAnimator : MonoBehaviour, IWeaponRig
{
    public enum PoseState { Neutral, Fire, Reload }
    [SerializeField] Animator animator;
    [SerializeField] MechWeaponAnimationSet animations;
    [Tooltip("Optional authored attachment bone, e.g. the axe's unanimated Barrel bone.")]
    [SerializeField] Transform placement;
    [Tooltip("The displayed axe/bolt follows the rig while loaded, and hides until reloaded after a shot.")]
    [SerializeField] Renderer[] loadedProjectileRenderers = new Renderer[0];
    Part part;
    IWeaponUser owner;
    IWeaponIdleArbiter equipment;
    IWeaponCarrier enemyOwner;
    AudioSource attackAudio;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    readonly AnimationClipPlayable[] clips = new AnimationClipPlayable[3];
    readonly float[] weights = new float[3];
    readonly float[] fromWeights = new float[3];
    float age, neutralTime, fireDuration, reloadDuration, blendAge, previewReadyAt;
    public Animator Animator => animator;
    public MechWeaponAnimationSet Animations => animations;
    public Transform Placement => placement;
    public PoseState CurrentPose { get; private set; }
    public int AttackSoundsPlayed { get; private set; }
    public bool MeleeSwingPlaying => CanAnimate && part.Stats != null && part.Stats.subtype == PartSubtype.Melee
        && CurrentPose == PoseState.Fire;
    public float PreviewCooldownRemaining => Mathf.Max(0f, previewReadyAt - Time.time);
    public bool CanAnimate => isActiveAndEnabled && part != null && part.isEquipped
        && (part.EquippedBy != null && part.EquippedBy.isActiveAndEnabled
            || Alive(enemyOwner) && enemyOwner.isActiveAndEnabled && enemyOwner.OwnsWeapon(this)) && graph.IsValid();
    public bool NeutralPlaying => CanAnimate && CurrentPose == PoseState.Neutral
        && (Alive(equipment) && equipment.isActiveAndEnabled && equipment.IdleWeapon == this
            || Alive(enemyOwner) && enemyOwner.NeutralReady && enemyOwner.Weapon == this);
    // The same clock can drive authored hit/release windows in the next combat step.
    public float NormalizedTime => CurrentPose == PoseState.Fire ? Mathf.Clamp01(age / Mathf.Max(0.01f, fireDuration))
        : CurrentPose == PoseState.Reload ? Mathf.Clamp01((age - fireDuration) / Mathf.Max(0.01f, reloadDuration))
        : animations != null && animations.neutral != null ? Mathf.Repeat(neutralTime / Mathf.Max(0.01f, animations.neutral.length), 1f) : 0f;

    static bool Alive(object wielder) => GameplayGate.Alive(wielder);

    void Awake()
    {
        part = GetComponent<Part>();
        // Dropping the part stops playback immediately, within the same frame.
        part.EquipStateChanged += OnEquipStateChanged;
    }
    void OnDestroy() { if (part != null) part.EquipStateChanged -= OnEquipStateChanged; }
    void OnEquipStateChanged(bool equipped) => RefreshEquipment();
    void OnEnable()
    {
        RefreshEquipment();
    }

    public void RefreshEquipment()
    {
        if (part == null) part = GetComponent<Part>();
        BindOwner();
        bool hasOwner = part.EquippedBy != null && part.EquippedBy.isActiveAndEnabled
            || Alive(enemyOwner) && enemyOwner.isActiveAndEnabled && enemyOwner.OwnsWeapon(this);
        if (!isActiveAndEnabled || !part.isEquipped || !hasOwner)
        {
            StopGraph();
            return;
        }
        if (graph.IsValid()) return;
        CreateGraph();
    }

    void CreateGraph()
    {
        if (animator == null || animations == null || animations.neutral == null || animations.fire == null) return;
        animator.applyRootMotion = false;
        animator.enabled = true;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create(name + " Weapon Poses");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer = AnimationMixerPlayable.Create(graph, 3);
        var motions = new[] { animations.neutral, animations.fire, animations.reload };
        for (int i = 0; i < motions.Length; i++)
        {
            weights[i] = fromWeights[i] = i == 0 ? 1f : 0f;
            if (motions[i] == null) continue;
            clips[i] = AnimationClipPlayable.Create(graph, motions[i]);
            clips[i].SetApplyFootIK(false);
            clips[i].SetApplyPlayableIK(false);
            clips[i].SetSpeed(0);
            graph.Connect(clips[i], 0, mixer, i);
            mixer.SetInputWeight(i, weights[i]);
        }
        AnimationPlayableOutput.Create(graph, "Weapon", animator).SetSourcePlayable(mixer);
        graph.Play();
        CurrentPose = PoseState.Neutral;
        RefreshLoadedProjectile();
        age = neutralTime = 0f;
        graph.Evaluate(0f);
    }

    void OnDisable()
    {
        if (owner != null) owner.WeaponAttackStarted -= OnAttack;
        owner = null;
        equipment = null;
        StopGraph();
    }

    void StopGraph()
    {
        if (attackAudio != null) attackAudio.Stop();
        if (graph.IsValid())
        {
            // Dropped/disabled parts must not retain a transient firing pose.
            for (int i = 0; i < 3; i++) mixer.SetInputWeight(i, i == 0 ? 1f : 0f);
            clips[0].SetTime(0);
            graph.Evaluate(0f);
            graph.Destroy();
        }
        if (animator != null) animator.enabled = false;
        age = neutralTime = 0f;
        CurrentPose = PoseState.Neutral;
        RefreshLoadedProjectile();
    }

    void Update() => RefreshEquipment();
    void LateUpdate() => Tick(Time.deltaTime);

    void BindOwner()
    {
        enemyOwner = isActiveAndEnabled && part != null && part.isEquipped ? GetComponentInParent<IWeaponCarrier>() : null;
        var next = isActiveAndEnabled && part != null && part.isEquipped && part.EquippedBy != null ? part.EquippedBy.GetComponent<IWeaponUser>() : null;
        if (next == owner) return;
        if (attackAudio != null) attackAudio.Stop();
        if (owner != null) owner.WeaponAttackStarted -= OnAttack;
        owner = next;
        equipment = owner != null ? owner.transform.GetComponent<IWeaponIdleArbiter>() : null;
        if (owner != null) owner.WeaponAttackStarted += OnAttack;
        if (graph.IsValid()) { age = 0f; ChangePose(PoseState.Neutral); }
    }

    void OnAttack(Part attacked)
    {
        if (attacked == part)
        {
            PlayAttack(Mathf.Max(0.01f, part.ReadyAt - Time.time));
            RefreshLoadedProjectile();
        }
    }

    void RefreshLoadedProjectile()
    {
        bool visible = owner == null || part == null || !part.isEquipped
            || part.RemainingAmmo > 0 && part.ReadyAt <= Time.time;
        foreach (var renderer in loadedProjectileRenderers) if (renderer != null) renderer.enabled = visible;
    }

    public bool PlayAttack(float cooldown, float requestedFireDuration = 0f)
    {
        RefreshEquipment();
        if (!CanAnimate) return false;
        equipment?.ResetWeaponIdle();
        cooldown = Mathf.Max(0.01f, cooldown);
        float authoredFire = Mathf.Max(0.01f, animations.fire.length);
        float authoredReload = animations.reload != null ? Mathf.Max(0.01f, animations.reload.length) : 0f;
        // A melee interval is the complete swing, including its authored return.
        // Slower/faster Fire Rate changes playback speed instead of adding idle recovery.
        bool melee = part.Stats != null && part.Stats.subtype == PartSubtype.Melee;
        if (melee) { fireDuration = cooldown; reloadDuration = 0f; }
        else
        {
            // Ranged weapons retain their existing fire/reload timing. An enemy's
            // overhead axe can explicitly request the full interval as its swing.
            fireDuration = Mathf.Min(authoredFire, cooldown * authoredFire / (authoredFire + authoredReload));
            if (requestedFireDuration > 0f) fireDuration = Mathf.Min(requestedFireDuration, cooldown);
            reloadDuration = authoredReload > 0f ? cooldown - fireDuration : 0f;
        }
        age = 0f;
        clips[1].SetTime(0f);
        ChangePose(PoseState.Fire);
        Tick(0f);
        // Player attacks start here on their actual shot/hit admission. Enemies
        // start with a telegraph; their carrier releases the sound with damage.
        if (enemyOwner == null) PlayAttackSound();
        else if (attackAudio != null) attackAudio.Stop();
        return true;
    }

    public void PlayAttackSound()
    {
        if (!CanAnimate || animations == null || animations.attackSound == null || animations.attackVolume <= 0f) return;
        if (attackAudio == null)
        {
            var audioObject = new GameObject("Weapon Attack Audio");
            audioObject.transform.SetParent(transform, false);
            attackAudio = audioObject.AddComponent<AudioSource>();
            attackAudio.playOnAwake = false;
            attackAudio.dopplerLevel = 0f;
            attackAudio.rolloffMode = AudioRolloffMode.Linear;
            attackAudio.minDistance = 4f;
            attackAudio.maxDistance = 40f;
        }
        // Each physical weapon owns one voice. Repeated attacks restart it,
        // avoiding stacked tails on short cooldowns; other weapons stay independent.
        attackAudio.Stop();
        attackAudio.clip = animations.attackSound;
        attackAudio.volume = animations.attackVolume;
        attackAudio.spatialBlend = owner != null ? 0.35f : 1f;
        attackAudio.Play();
        AttackSoundsPlayed++;
    }

    public bool TryAnimationOnlyAttack()
    {
        if (animations == null || !animations.animationOnly || PreviewCooldownRemaining > 0f) return false;
        float cooldown = part != null && part.Stats != null ? Mathf.Max(0.01f, part.Stats.ShotInterval) : 1f;
        if (!PlayAttack(cooldown)) return false;
        previewReadyAt = Time.time + cooldown;
        return true;
    }

    public void Tick(float deltaTime)
    {
        if (!isActiveAndEnabled || !graph.IsValid()) return;
        if (!CanAnimate) { RefreshEquipment(); return; }
        if (CombatHitStop.IsFrozen(Alive(owner) ? owner.transform : Alive(enemyOwner) ? enemyOwner.transform : null)) return;
        deltaTime = Mathf.Max(0f, deltaTime);
        neutralTime = NeutralPlaying ? neutralTime + deltaTime : 0f;
        clips[0].SetTime(Mathf.Repeat(neutralTime, Mathf.Max(0.01f, animations.neutral.length)));
        if (CurrentPose != PoseState.Neutral)
        {
            age += deltaTime;
            if (age < fireDuration)
                clips[1].SetTime(age / fireDuration * animations.fire.length);
            else if (reloadDuration > 0f && age < fireDuration + reloadDuration)
            {
                clips[1].SetTime(animations.fire.length);
                ChangePose(PoseState.Reload);
                clips[2].SetTime((age - fireDuration) / reloadDuration * animations.reload.length);
            }
            else ChangePose(PoseState.Neutral);
        }
        blendAge += deltaTime;
        float blend = animations.blendDuration > 0f ? Mathf.Clamp01(blendAge / animations.blendDuration) : 1f;
        for (int i = 0; i < weights.Length; i++)
        {
            weights[i] = Mathf.Lerp(fromWeights[i], i == (int)CurrentPose ? 1f : 0f, blend);
            mixer.SetInputWeight(i, weights[i]);
        }
        graph.Evaluate(0f);
        RefreshLoadedProjectile();
    }

    void ChangePose(PoseState pose)
    {
        if (CurrentPose == pose) return;
        for (int i = 0; i < weights.Length; i++) fromWeights[i] = weights[i];
        CurrentPose = pose;
        blendAge = 0f;
    }
}
