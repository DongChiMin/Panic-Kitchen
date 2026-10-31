using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class AuditAssetPackShaders
{
    public static string Run()
    {
        var rows = new SortedSet<string>();
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" });
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Transform visual = prefab != null ? prefab.transform.Find("__AssetPackVisual") : null;
            if (visual == null) continue;

            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material == null)
                {
                    rows.Add("MISSING MATERIAL | " + path);
                    continue;
                }

                string materialPath = AssetDatabase.GetAssetPath(material);
                string shaderName = material.shader != null ? material.shader.name : "NULL";
                bool supported = material.shader != null && material.shader.isSupported;
                rows.Add($"{(supported ? "OK" : "BROKEN")} | {shaderName} | {materialPath} | used by {path}");
            }
        }

        RenderPipelineAsset graphics = GraphicsSettings.defaultRenderPipeline;
        RenderPipelineAsset quality = QualitySettings.renderPipeline;
        return $"Graphics={graphics?.GetType().Name}:{graphics?.name}; Quality={quality?.GetType().Name}:{quality?.name}\n" +
               string.Join("\n", rows);
    }
}
