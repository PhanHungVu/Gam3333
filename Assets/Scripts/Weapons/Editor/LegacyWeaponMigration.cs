using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Converts the old all-in-one GreyboxArmWeapon / GreyboxShoulderWeapon components into weapon
// modules. Safe to run repeatedly: it only touches objects that still carry a legacy component.
//   1. Scene objects that are not prefab instances are converted in place.
//   2. Prefab assets are converted (instances in every scene follow).
//   3. Scene instance overrides of the old components (e.g. keepAuthoredStats on Zoo pickups)
//      are re-applied to the new modules.
// Batch: Unity -batchmode -executeMethod LegacyWeaponMigration.RunBatch -quit
public static class LegacyWeaponMigration
{
    [MenuItem("Tools/Lithomachia/Migrate Legacy Greybox Weapons")]
    public static void MigrateAll()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before migrating weapons.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try { Debug.Log("WEAPON MIGRATION: " + Run()); }
        finally { if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup); }
    }

    public static void RunBatch()
    {
        string summary = Run();
        Debug.Log("WEAPON MIGRATION: " + summary);
    }

    // A scene prefab instance whose legacy component had values to carry over.
    sealed class PendingInstance { public string scene, partId, json; public bool arm; }

    static string Run()
    {
        int sceneObjects = 0, prefabs = 0, overrides = 0;
        var pending = new List<PendingInstance>();
        var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => !path.Contains("/.")).ToArray();

        // 1. Scenes: convert loose objects, remember instance values before their prefabs change.
        foreach (var path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            bool dirty = false;
            foreach (var legacy in Legacy(scene.GetRootGameObjects()))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(legacy))
                {
                    var part = legacy.GetComponent<Part>();
                    pending.Add(new PendingInstance
                    {
                        scene = path, arm = legacy is GreyboxArmWeapon, json = EditorJsonUtility.ToJson(legacy),
                        partId = GlobalObjectId.GetGlobalObjectIdSlow(part).ToString()
                    });
                    continue;
                }
                Convert(legacy); dirty = true; sceneObjects++;
            }
            if (dirty) EditorSceneManager.SaveScene(scene);
        }

        // 2. Prefab assets that own a legacy component (not one inherited from a nested prefab).
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("/.")) continue;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.GetComponentsInChildren<GreyboxArmWeapon>(true).Length == 0
                && asset.GetComponentsInChildren<GreyboxShoulderWeapon>(true).Length == 0) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = false;
                foreach (var legacy in Legacy(new[] { root }))
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(legacy)) continue;
                    Convert(legacy); changed = true;
                }
                if (changed) { PrefabUtility.SaveAsPrefabAsset(root, path); prefabs++; }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();

        // 3. Re-apply instance values; only values that differ from the new prefab become overrides.
        foreach (var group in pending.GroupBy(p => p.scene))
        {
            var scene = EditorSceneManager.OpenScene(group.Key, OpenSceneMode.Single);
            bool dirty = false;
            foreach (var entry in group)
            {
                if (!GlobalObjectId.TryParse(entry.partId, out var id)
                    || !(GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) is Part part)) continue;
                var holder = new GameObject("Legacy values") { hideFlags = HideFlags.HideAndDontSave };
                try
                {
                    holder.SetActive(false);
                    holder.AddComponent<Part>();
                    MonoBehaviour values = entry.arm ? holder.AddComponent<GreyboxArmWeapon>() : (MonoBehaviour)holder.AddComponent<GreyboxShoulderWeapon>();
                    EditorJsonUtility.FromJsonOverwrite(entry.json, values);
                    ApplyValues(values, part.gameObject, addModules: false);
                    foreach (var component in part.GetComponents<Component>()) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                    dirty = true; overrides++;
                }
                finally { Object.DestroyImmediate(holder); }
            }
            if (dirty) EditorSceneManager.SaveScene(scene);
        }
        return $"{sceneObjects} scene object(s), {prefabs} prefab(s), {overrides} scene instance(s) re-applied.";
    }

    static IEnumerable<MonoBehaviour> Legacy(IEnumerable<GameObject> roots)
    {
        foreach (var root in roots)
        {
            foreach (var arm in root.GetComponentsInChildren<GreyboxArmWeapon>(true)) yield return arm;
            foreach (var shoulder in root.GetComponentsInChildren<GreyboxShoulderWeapon>(true)) yield return shoulder;
        }
    }

    static void Convert(MonoBehaviour legacy)
    {
        ApplyValues(legacy, legacy.gameObject, addModules: true);
        Object.DestroyImmediate(legacy, true);
    }

    // Copies every legacy value onto the Part and the matching modules (adding them when asked).
    static void ApplyValues(MonoBehaviour legacy, GameObject target, bool addModules)
    {
        var part = target.GetComponent<Part>();
        // Modules were already added by ConfigureArm/ConfigureShoulder; only fill in the ones this weapon has.
        T Module<T>() where T : Component => target.GetComponent<T>();

        if (legacy is GreyboxArmWeapon arm)
        {
            if (part != null) part.keepAuthoredStats = arm.keepAuthoredStats;
            int index = (int)arm.weapon - (int)GreyboxArmWeapon.Weapon.Minigun;
            if (addModules) GreyboxWeaponModules.ConfigureArm(target, index, part != null ? part.data : null);
            var shotgun = Module<ShotgunPattern>();
            if (shotgun != null) { shotgun.pellets = arm.pellets; shotgun.pelletSpreadAngle = arm.pelletSpreadAngle; }
            var melee = Module<MeleeHitboxProfile>();
            if (melee != null)
            {
                melee.meleeWidth = arm.meleeWidth; melee.meleeHeight = arm.meleeHeight; melee.strikeSpacing = arm.punchSpacing;
                melee.strikes = arm.weapon == GreyboxArmWeapon.Weapon.PunchyArm ? 3 : 1;
            }
            var lifesteal = Module<Lifesteal>();
            if (lifesteal != null) lifesteal.lifesteal = arm.lifesteal;
            var hook = Module<HookPull>();
            if (hook != null) { hook.pullSpeed = arm.pullSpeed; hook.pullStoppingDistance = arm.pullStoppingDistance; hook.pullTimeout = arm.pullTimeout; }
            return;
        }

        var shoulder = (GreyboxShoulderWeapon)legacy;
        if (part != null) part.keepAuthoredStats = shoulder.keepAuthoredStats;
        if (addModules) GreyboxWeaponModules.ConfigureShoulder(target, (int)shoulder.weapon - (int)GreyboxShoulderWeapon.Weapon.Shield, shoulder.debugMaterial);
        foreach (var action in target.GetComponents<WeaponActionModule>()) action.debugMaterial = shoulder.debugMaterial;
        var shield = Module<ShieldAction>();
        if (shield != null)
        {
            shield.blockDuration = shoulder.blockDuration; shield.blockAllDirections = shoulder.blockAllDirections;
            shield.frontalHalfAngle = shoulder.frontalHalfAngle; if (addModules) shield.shieldVisual = shoulder.shieldVisual;
        }
        var ring = Module<RingSweepAction>();
        if (ring != null)
        {
            ring.ringRangeScale = shoulder.ringRangeScale; ring.ringThicknessScale = shoulder.ringThicknessScale;
            ring.ringSweepSeconds = shoulder.ringSweepSeconds; ring.ringHalfHeight = shoulder.ringHalfHeight;
            if (addModules) { ring.rockVisual = shoulder.rockVisual; ring.rope = shoulder.rope; }
        }
        var mortar = Module<ArcTrajectory>();
        if (mortar != null) { mortar.mortarGravity = shoulder.mortarGravity; mortar.mortarMinimumFlight = shoulder.mortarMinimumFlight; }
        var salvo = Module<SalvoPattern>();
        if (salvo != null) { salvo.salvoFanAngle = shoulder.salvoFanAngle; salvo.salvoLaunchSpacing = shoulder.salvoLaunchSpacing; }
        var tentacle = Module<TentacleStrikeAction>();
        if (tentacle != null)
        {
            tentacle.tentacleWidth = shoulder.tentacleWidth; tentacle.tentacleHeight = shoulder.tentacleHeight;
            tentacle.tentacleSeconds = shoulder.tentacleSeconds; if (addModules) tentacle.tentacleVisual = shoulder.tentacleVisual;
        }
        var chain = Module<ChainLightningAction>();
        if (chain != null)
        {
            chain.chainDistance = shoulder.chainDistance; chain.maximumChainTargets = shoulder.maximumChainTargets;
            chain.lightningSeconds = shoulder.lightningSeconds;
        }
    }
}
