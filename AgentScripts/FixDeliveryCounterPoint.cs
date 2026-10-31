using System;
using PanicKitchen.Network.Gameplay;
using PanicKitchen.Stations;
using UnityEditor;
using UnityEngine;

public static class FixDeliveryCounterPoint
{
    private const string PrefabPath = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/DeliveryCounter/Prefab/DeliveryCounter.prefab";

    public static string Run()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // The legacy placeholder prefab stretched its root on X. The imported authored
            // counter already has the intended proportions, so inheriting that scale pulls
            // the canopy and serving surface several metres apart.
            root.transform.localScale = Vector3.one;

            Transform visual = root.transform.Find("__AssetPackVisual");
            Transform worktop = FindRecursive(visual, "Worktop");
            if (worktop == null) throw new InvalidOperationException("Could not find __AssetPackVisual/Worktop.");
            Renderer renderer = worktop.GetComponent<Renderer>();
            if (renderer == null) throw new InvalidOperationException("Worktop has no Renderer.");

            Bounds localBounds = ToLocalBounds(root.transform, renderer.bounds);
            Transform point = root.transform.Find("DeliveryPoint");
            if (point == null)
            {
                var pointObject = new GameObject("DeliveryPoint");
                point = pointObject.transform;
                point.SetParent(root.transform, false);
            }
            point.localPosition = new Vector3(localBounds.center.x, localBounds.max.y + 0.08f, localBounds.center.z);
            point.localRotation = Quaternion.identity;
            point.localScale = Vector3.one;

            BoxCollider collider = root.GetComponent<BoxCollider>();
            if (collider == null) collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(localBounds.center.x, localBounds.center.y, localBounds.center.z);
            collider.size = new Vector3(
                Mathf.Max(0.3f, localBounds.size.x),
                Mathf.Max(0.8f, localBounds.size.y),
                Mathf.Max(0.65f, localBounds.size.z));

            DeliveryCounterNetworkAdapter adapter = root.GetComponent<DeliveryCounterNetworkAdapter>();
            SerializedObject adapterSerialized = new SerializedObject(adapter);
            adapterSerialized.FindProperty("_holdPoint").objectReferenceValue = point;
            adapterSerialized.ApplyModifiedPropertiesWithoutUndo();

            DeliveryCounter deliveryCounter = root.GetComponent<DeliveryCounter>();
            SerializedObject counterSerialized = new SerializedObject(deliveryCounter);
            counterSerialized.FindProperty("_renderer").objectReferenceValue = renderer;
            counterSerialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            return $"DeliveryPoint={point.localPosition}; collider center={collider.center}, size={collider.size}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    public static string Validate()
    {
        GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Transform point = root.transform.Find("DeliveryPoint");
        BoxCollider collider = root.GetComponent<BoxCollider>();
        DeliveryCounterNetworkAdapter adapter = root.GetComponent<DeliveryCounterNetworkAdapter>();
        SerializedObject serialized = new SerializedObject(adapter);
        Transform assigned = serialized.FindProperty("_holdPoint").objectReferenceValue as Transform;
        if (point == null || collider == null || assigned != point)
            throw new InvalidOperationException("Delivery counter point/collider assignment is invalid.");
        return $"Validated DeliveryPoint at {point.localPosition}, collider center {collider.center}, size {collider.size}.";
    }

    private static Transform FindRecursive(Transform root, string name)
    {
        if (root == null) return null;
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        return null;
    }

    private static Bounds ToLocalBounds(Transform root, Bounds world)
    {
        Vector3 min = world.min;
        Vector3 max = world.max;
        Bounds result = new Bounds(root.InverseTransformPoint(min), Vector3.zero);
        for (int x = 0; x < 2; x++)
        for (int y = 0; y < 2; y++)
        for (int z = 0; z < 2; z++)
            result.Encapsulate(root.InverseTransformPoint(new Vector3(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z)));
        return result;
    }
}
