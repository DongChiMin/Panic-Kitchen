using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BuildAssetPackGameplay
{
    private const string VisualName = "__AssetPackVisual";

    private sealed class VisualMap
    {
        public readonly string GameplayPrefab;
        public readonly string VisualPrefab;
        public readonly Vector3 Position;
        public readonly Vector3 Rotation;
        public readonly Vector3 Scale;

        public VisualMap(string gameplayPrefab, string visualPrefab, Vector3 position, Vector3 rotation, Vector3 scale)
        {
            GameplayPrefab = gameplayPrefab;
            VisualPrefab = visualPrefab;
            Position = position;
            Rotation = rotation;
            Scale = scale;
        }
    }

    public static string All()
    {
        var maps = new List<VisualMap>
        {
            Map("Stations/CounterTop/Prefab/CounterTop.prefab", "shared_kitchen/countertop_01_standard_wood.prefab"),
            Map("Stations/ChoppingBoard/Prefab/ChoppingBoard.prefab", "shared_kitchen/countertop_01_chopping_board_wood.prefab"),
            Map("Stations/IngredientCrate/Prefab/IngredientCrate.prefab", "shared_kitchen/dispenser_crate_01.prefab"),
            Map("Stations/TrashCan/Prefab/TrashCan.prefab", "shared_kitchen/workstation_bin_01.prefab"),
            Map("Stations/StoveStation/Prefab/StoveStation.prefab", "shared_kitchen/workstation_cooker_01.prefab"),
            Map("Stations/SinkStation/Prefab/SinkStation.prefab", "shared_kitchen/workstation_sink_01_wood.prefab"),
            Map("Stations/PlateStation/Prefab/PlateStation.prefab", "shared_kitchen/workstation_plate_return.prefab"),
            Map("Stations/DeliveryCounter/Prefab/DeliveryCounter.prefab", "shared_kitchen/workstation_plate_station.prefab"),
            Map("Holdables/Pot/Prefab/Pot.prefab", "utensils/utensil_pot_01.prefab"),
            Map("Holdables/Plate/Prefab/Plate.prefab", "shared_kitchen/equipment_plate_01.prefab"),
            Map("Holdables/Ingredient/Prefab/Tomato.prefab", "ingredients/Tomato.prefab"),
            Map("Holdables/Ingredient/Prefab/Tomato_Chopped.prefab", "ingredients/ChoppedTomato.prefab"),
            Map("Holdables/Ingredient/Prefab/Cabbage.prefab", "ingredients/Lettuce.prefab"),
            Map("Holdables/Ingredient/Prefab/Cabbage_Chopped.prefab", "ingredients/ChoppedLettuce.prefab")
        };

        int changed = 0;
        var errors = new List<string>();
        foreach (VisualMap map in maps)
        {
            try
            {
                ReplaceVisual(map);
                changed++;
            }
            catch (Exception exception)
            {
                errors.Add($"{map.GameplayPrefab}: {exception.Message}");
            }
        }

        try
        {
            AddTutorialFloor();
            changed++;
        }
        catch (Exception exception)
        {
            errors.Add($"Tutorial floor: {exception.Message}");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (errors.Count > 0)
            throw new InvalidOperationException($"Updated {changed} prefabs, but failed:\n" + string.Join("\n", errors));

        Debug.Log($"[AssetPackSetup] Updated {changed} gameplay/level prefabs from AssetPackGame.");
        return $"Updated {changed} gameplay/level prefabs.";
    }

    public static string Validate()
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[]
        {
            "Assets/_Project/Modules/F2_RuntimeEntities",
            "Assets/_Project/Modules/F3_ItemData/Data/Level/Prefab"
        });

        int visualRoots = 0;
        int missingScripts = 0;
        var invalid = new List<string>();
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.transform.Find(VisualName) == null) continue;

            visualRoots++;
            int missing = CountMissingScripts(asset);
            missingScripts += missing;
            Renderer[] renderers = asset.transform.Find(VisualName).GetComponentsInChildren<Renderer>(true);
            bool hasEnabledRenderer = Array.Exists(renderers, renderer => renderer.enabled);
            if (missing > 0 || !hasEnabledRenderer)
                invalid.Add($"{path} (missingScripts={missing}, enabledVisual={hasEnabledRenderer})");
        }

        if (visualRoots < 15 || missingScripts > 0 || invalid.Count > 0)
            throw new InvalidOperationException($"visualRoots={visualRoots}, missingScripts={missingScripts}\n" + string.Join("\n", invalid));

        string message = $"Validated {visualRoots} updated prefabs; no missing scripts and every visual has an enabled renderer.";
        Debug.Log("[AssetPackSetup] " + message);
        return message;
    }

    private static int CountMissingScripts(GameObject root)
    {
        int count = 0;
        foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
        {
            Component[] components = transform.GetComponents<Component>();
            foreach (Component component in components)
                if (component == null) count++;
        }
        return count;
    }

    private static VisualMap Map(string gameplayRelative, string visualRelative)
    {
        return new VisualMap(
            "Assets/_Project/Modules/F2_RuntimeEntities/" + gameplayRelative,
            "Assets/AssetPackGame/prefabs/" + visualRelative,
            Vector3.zero,
            Vector3.zero,
            Vector3.one);
    }

    private static void ReplaceVisual(VisualMap map)
    {
        GameObject visualAsset = AssetDatabase.LoadAssetAtPath<GameObject>(map.VisualPrefab);
        if (visualAsset == null) throw new InvalidOperationException($"Missing visual prefab '{map.VisualPrefab}'.");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(map.GameplayPrefab) == null)
            throw new InvalidOperationException($"Missing gameplay prefab '{map.GameplayPrefab}'.");

        GameObject root = PrefabUtility.LoadPrefabContents(map.GameplayPrefab);
        try
        {
            Transform oldVisual = root.transform.Find(VisualName);
            if (oldVisual != null) UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);

            DisableLegacyRenderers(root);

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(visualAsset, root.transform);
            PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            visual.name = VisualName;
            visual.transform.localPosition = map.Position;
            visual.transform.localRotation = Quaternion.Euler(map.Rotation);
            visual.transform.localScale = map.Scale;
            StripGameplayComponents(visual);

            // The imported sink includes three always-visible decorative dirty plates.
            // Gameplay spawns and tracks real dirty plates separately, so keep the basin empty initially.
            if (map.GameplayPrefab.EndsWith("SinkStation.prefab", StringComparison.OrdinalIgnoreCase))
            {
                foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
                {
                    if (child != visual.transform && child.name == "DirtyPlate")
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, map.GameplayPrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void DisableLegacyRenderers(GameObject root)
    {
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            GameObject nestedRoot = PrefabUtility.GetNearestPrefabInstanceRoot(renderer.gameObject);
            if (nestedRoot != null && nestedRoot != root) continue;
            renderer.enabled = false;
        }
    }

    private static void StripGameplayComponents(GameObject visual)
    {
        foreach (Transform transform in visual.GetComponentsInChildren<Transform>(true))
        {
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
            Component[] components = transform.GetComponents<Component>();
            foreach (Component component in components)
            {
                if (component == null || component is Transform || component is Renderer || component is MeshFilter)
                    continue;

                UnityEngine.Object.DestroyImmediate(component);
            }

            transform.gameObject.layer = visual.transform.parent != null
                ? visual.transform.parent.gameObject.layer
                : 0;
        }
    }

    private static void AddTutorialFloor()
    {
        const string layoutPath = "Assets/_Project/Modules/F3_ItemData/Data/Level/Prefab/Layout_Tutorial.prefab";
        const string floorPath = "Assets/AssetPackGame/prefabs/shared_kitchen/floor_tiled_blue_01.prefab";

        GameObject floorAsset = AssetDatabase.LoadAssetAtPath<GameObject>(floorPath);
        if (floorAsset == null) throw new InvalidOperationException($"Missing floor prefab '{floorPath}'.");

        GameObject root = PrefabUtility.LoadPrefabContents(layoutPath);
        try
        {
            Transform oldVisual = root.transform.Find(VisualName);
            if (oldVisual != null) UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);

            var holder = new GameObject(VisualName);
            holder.transform.SetParent(root.transform, false);

            GameObject floor = (GameObject)PrefabUtility.InstantiatePrefab(floorAsset, holder.transform);
            PrefabUtility.UnpackPrefabInstance(floor, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            floor.name = "Floor";
            floor.transform.localPosition = new Vector3(0.8f, 0f, -2.4f);
            floor.transform.localRotation = Quaternion.identity;
            StripGameplayComponents(floor);
            FitFloorToSize(floor, 18f, 12f);

            PrefabUtility.SaveAsPrefabAsset(root, layoutPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void FitFloorToSize(GameObject floor, float targetX, float targetZ)
    {
        Renderer[] renderers = floor.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        float scaleX = bounds.size.x > 0.001f ? targetX / bounds.size.x : 1f;
        float scaleZ = bounds.size.z > 0.001f ? targetZ / bounds.size.z : 1f;
        floor.transform.localScale = new Vector3(scaleX, 1f, scaleZ);
    }
}
