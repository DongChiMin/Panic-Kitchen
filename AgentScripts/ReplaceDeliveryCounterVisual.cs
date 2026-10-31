using System;
using UnityEditor;
using UnityEngine;

public static class ReplaceDeliveryCounterVisual
{
    public static string Run()
    {
        Replace(
            "Assets/_Project/Modules/F2_RuntimeEntities/Stations/DeliveryCounter/Prefab/DeliveryCounter.prefab",
            "Assets/AssetPackGame/prefabs/shared_kitchen/workstation_plate_station.prefab");
        Replace(
            "Assets/_Project/Modules/F2_RuntimeEntities/Stations/PlateStation/Prefab/PlateStation.prefab",
            "Assets/AssetPackGame/prefabs/shared_kitchen/workstation_plate_return.prefab");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "Swapped visuals: DeliveryCounter=plate_station (ThePass), PlateStation=plate_return (dirty plates).";
    }

    private static void Replace(string targetPath, string visualPath)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(visualPath);
        if (source == null) throw new InvalidOperationException("Missing station visual: " + visualPath);

        GameObject root = PrefabUtility.LoadPrefabContents(targetPath);
        try
        {
            Transform oldVisual = root.transform.Find("__AssetPackVisual");
            if (oldVisual != null) UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            visual.name = "__AssetPackVisual";
            visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            visual.transform.localScale = Vector3.one;

            foreach (Collider component in visual.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(component);
            foreach (MonoBehaviour component in visual.GetComponentsInChildren<MonoBehaviour>(true))
                UnityEngine.Object.DestroyImmediate(component);
            foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
                child.gameObject.layer = root.layer;
            }

            Renderer renderer = visual.GetComponentInChildren<Renderer>(true);
            if (renderer == null) throw new InvalidOperationException("Station visual has no renderer: " + visualPath);

            var counter = root.GetComponent<PanicKitchen.Stations.DeliveryCounter>();
            if (counter != null)
            {
                var serialized = new SerializedObject(counter);
                serialized.FindProperty("_renderer").objectReferenceValue = renderer;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var plateStation = root.GetComponent<PanicKitchen.Stations.PlateStation>();
            if (plateStation != null)
            {
                var serialized = new SerializedObject(plateStation);
                serialized.FindProperty("_renderer").objectReferenceValue = renderer;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, targetPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

    }
}
