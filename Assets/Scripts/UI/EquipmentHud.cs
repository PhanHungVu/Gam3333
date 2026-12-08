using UnityEngine;

// Base for HUD panels built from the local player's equipment (weapons, abilities). Finds the
// player (who may spawn after the HUD), follows its EquipmentChanged event, and asks the panel to
// rebuild. Panels only describe how they build and clear their cells.
public abstract class EquipmentHud : MonoBehaviour
{
    [Header("Player binding")]
    [Tooltip("Seconds between searches while no player is in the scene yet.")]
    [SerializeField, Min(0.1f)] float playerSearchInterval = 0.5f;
    EquipManager equipment;
    float nextPlayerSearch;

    public EquipManager Equipment => equipment;

    protected abstract void Rebuild();
    protected abstract void Clear();

    protected virtual void OnEnable()
    {
        // Cells are built from live equipment, so nothing is created while editing the prefab.
        if (!Application.isPlaying) return;
        BindPlayer(CombatHudBinding.FindEquipment());
        Rebuild();
    }

    protected virtual void OnDisable()
    {
        if (!Application.isPlaying) return;
        Clear();
        BindPlayer(null);
    }

    protected virtual void LateUpdate()
    {
        // The scene player may be spawned after the HUD, so keep looking until it is found.
        if (equipment != null || Time.unscaledTime < nextPlayerSearch) return;
        nextPlayerSearch = Time.unscaledTime + playerSearchInterval;
        BindPlayer(CombatHudBinding.FindEquipment());
    }

    void BindPlayer(EquipManager manager)
    {
        if (manager == equipment) return;
        if (equipment != null) equipment.EquipmentChanged -= Rebuild;
        equipment = manager;
        if (equipment != null) equipment.EquipmentChanged += Rebuild;
        Rebuild();
    }
}
