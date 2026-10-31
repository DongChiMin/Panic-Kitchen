using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class RemoveSinkDecorativeDirtyPlates
{
    private const string PrefabPath = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/SinkStation/Prefab/SinkStation.prefab";

    public static string Run()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        int removed = 0;
        try
        {
            Transform visual = root.transform.Find("__AssetPackVisual");
            if (visual == null) throw new InvalidOperationException("SinkStation is missing __AssetPackVisual.");

            Transform[] decorativePlates = visual.GetComponentsInChildren<Transform>(true)
                .Where(child => child != visual && child.name == "DirtyPlate")
                .ToArray();

            foreach (Transform plate in decorativePlates)
            {
                UnityEngine.Object.DestroyImmediate(plate.gameObject);
                removed++;
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"Removed {removed} always-visible decorative dirty plates from SinkStation visual.";
    }
}
