using System.Collections.Generic;
using UnityEngine;

// The abilities HUD beside the weapons HUD: one small pod per ability the mech carries. Head,
// torso and legs each own one ability, so the pods follow the equipped parts and are rebuilt
// whenever the equipment changes. Pods read left to right as Head, Torso, Legs next to the
// weapons HUD. Ability code calls Activate(slot) when an ability fires; the pod then dims its
// sprite and counts that part's Ability Cooldown stat down.
[DisallowMultipleComponent]
[DefaultExecutionOrder(360)]
public sealed class MechAbilitiesHud : EquipmentHud
{
    // Only these slots own abilities; arms and shoulders are weapons and belong to the weapons HUD.
    static readonly PartCategory[] AbilitySlots = { PartCategory.Head, PartCategory.Torso, PartCategory.Legs };

    [Header("Row prefab")]
    [SerializeField] AbilitiesHudPod podPrefab;
    [SerializeField] Vector2 podSize = new Vector2(90f, 90f);
    [Tooltip("Gap between pods. Wide enough for the cooldown number and the key chip above each pod.")]
    [SerializeField, Min(0f)] float podSpacing = 20f;
    [Tooltip("Height kept above each pod for its key label chip, so the row fits inside the HUD rect.")]
    [SerializeField, Min(0f)] float podHeaderHeight = 20f;

    readonly List<AbilitiesHudPod> pods = new List<AbilitiesHudPod>();
    RectTransform layout;

    public IReadOnlyList<AbilitiesHudPod> Pods => pods;

    void Awake() => layout = (RectTransform)transform;

    protected override void Rebuild()
    {
        Clear();
        if (Equipment == null || podPrefab == null) return;
        foreach (var slot in AbilitySlots)
        {
            var part = Equipment.GetEquipped(slot);
            if (part == null || part.Stats == null) continue;
            var pod = Instantiate(podPrefab, transform, false);
            pod.Bind(part);
            pods.Add(pod);
        }
        Layout();
    }

    protected override void Clear()
    {
        foreach (var pod in pods)
        {
            if (pod == null) continue;
            // Hide at once: Destroy removes the object at the end of the frame, after this rebuild.
            pod.gameObject.SetActive(false);
            Destroy(pod.gameObject);
        }
        pods.Clear();
    }

    // Fires the ability in a slot: the pod dims its sprite and counts the cooldown down. Returns
    // false when that slot has no ability pod, so an ability system can ignore mounts without one.
    public bool Activate(PartCategory slot)
    {
        return ReportAcceptedActivation(slot);
    }

    // Compatibility entry point for gameplay. Never wire this to a raw key press/request.
    public bool ReportAcceptedActivation(PartCategory slot)
    {
        var part = Equipment != null ? Equipment.GetEquipped(slot) : null;
        if (part == null || part.Stats == null || (slot != PartCategory.Head && slot != PartCategory.Torso && slot != PartCategory.Legs)) return false;
        return PartAbilityCooldown.For(part).ConfirmActivation(Mathf.Max(0, part.Stats.GetStat(StatType.AbilityCooldown)));
    }

    // Inspector debug helper: confirms every ability slot through the same path gameplay uses, so a
    // cooldown can be started without an ability system. Returns how many cooldowns started.
    public int ActivateAll()
    {
        int started = 0;
        foreach (var slot in AbilitySlots) if (Activate(slot)) started++;
        return started;
    }

    // Pods sit next to the weapons HUD and grow leftwards, so the row keeps its right edge and
    // reads Head, Torso, Legs from left to right whichever parts are equipped. They anchor to the
    // bottom of the rect, so the space kept for the key chip above them cannot push them off spot.
    void Layout()
    {
        if (layout == null) return;
        for (int i = 0; i < pods.Count; i++)
        {
            var row = (RectTransform)pods[i].transform;
            row.anchorMin = row.anchorMax = new Vector2(1f, 0f);
            row.pivot = row.anchorMin;
            row.sizeDelta = podSize;
            row.anchoredPosition = new Vector2(-(pods.Count - 1 - i) * (podSize.x + podSpacing), 0f);
        }
        float width = pods.Count > 0 ? pods.Count * podSize.x + (pods.Count - 1) * podSpacing : 0f;
        layout.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        layout.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, podSize.y + podHeaderHeight);
    }
}
