using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class NormalizeStationVisuals
{
    private const string StationFolder = "Assets/_Project/Modules/F2_RuntimeEntities/Stations";

    public static string Run()
    {
        int changed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { StationFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.transform.Find("__AssetPackVisual") == null) continue;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform visual = root.transform.Find("__AssetPackVisual");
                BoxCollider collider = root.GetComponent<BoxCollider>();
                if (visual == null || collider == null) continue;

                Normalize(root.transform, visual, collider);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                changed++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        return $"Normalized {changed} station visuals to their gameplay colliders.";
    }

    public static string RestoreOriginalTransforms()
    {
        int changed = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { StationFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.transform.Find("__AssetPackVisual") == null) continue;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform visual = root.transform.Find("__AssetPackVisual");
                if (visual == null) continue;
                visual.localPosition = Vector3.zero;
                visual.localScale = Vector3.one;
                PrefabUtility.SaveAsPrefabAsset(root, path);
                changed++;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        return $"Restored original visual scale and pivot on {changed} station prefabs.";
    }

    private static void Normalize(Transform root, Transform visual, BoxCollider collider)
    {
        visual.localScale = Vector3.one;
        visual.localPosition = Vector3.zero;
        if (!TryGetLocalBounds(root, visual, out Bounds bounds)) return;

        float targetX = Mathf.Max(0.1f, collider.size.x * 0.96f);
        float targetZ = Mathf.Max(0.1f, collider.size.z * 0.96f);
        float scaleX = bounds.size.x > 0.001f ? targetX / bounds.size.x : 1f;
        float scaleZ = bounds.size.z > 0.001f ? targetZ / bounds.size.z : 1f;
        float uniformScale = Mathf.Min(scaleX, scaleZ);
        visual.localScale = Vector3.one * uniformScale;

        if (!TryGetLocalBounds(root, visual, out bounds)) return;
        Vector3 colliderBottomCenter = collider.center - Vector3.up * (collider.size.y * 0.5f);
        Vector3 boundsBottomCenter = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        visual.localPosition += colliderBottomCenter - boundsBottomCenter;
    }

    private static bool TryGetLocalBounds(Transform root, Transform visual, out Bounds bounds)
    {
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        bool initialized = false;
        bounds = default;
        foreach (Renderer renderer in renderers)
        {
            if (renderer is SpriteRenderer) continue;
            Bounds world = renderer.bounds;
            Vector3 min = world.min;
            Vector3 max = world.max;
            for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
            for (int z = 0; z < 2; z++)
            {
                Vector3 point = root.InverseTransformPoint(new Vector3(x == 0 ? min.x : max.x, y == 0 ? min.y : max.y, z == 0 ? min.z : max.z));
                if (!initialized)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    initialized = true;
                }
                else bounds.Encapsulate(point);
            }
        }
        return initialized;
    }
}
