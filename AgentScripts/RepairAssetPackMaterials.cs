using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class RepairAssetPackMaterials
{
    private const string OutputFolder = "Assets/_Project/Generated/AssetPackMaterials";

    public static string Run()
    {
        EnsureFolder(OutputFolder);
        var generated = new Dictionary<string, Material>();
        int changedPrefabs = 0;
        int replacedSlots = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
        {
            string prefabPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (asset == null || asset.transform.Find("__AssetPackVisual") == null) continue;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            bool changed = false;
            try
            {
                Transform visual = root.transform.Find("__AssetPackVisual");
                foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        Material source = materials[i];
                        if (source != null && source.shader != null && source.shader.isSupported &&
                            source.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                            continue;

                        string key = source != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source)) : "missing";
                        bool particle = renderer is ParticleSystemRenderer;
                        key += particle ? "_particle" : "_lit";
                        if (!generated.TryGetValue(key, out Material replacement))
                        {
                            replacement = CreateOrUpdateMaterial(source, key, particle);
                            generated[key] = replacement;
                        }

                        materials[i] = replacement;
                        changed = true;
                        replacedSlots++;
                    }

                    if (changed) renderer.sharedMaterials = materials;
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    changedPrefabs++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        string result = $"Repaired {replacedSlots} material slots in {changedPrefabs} prefabs; generated {generated.Count} URP materials.";
        Debug.Log("[AssetPackURP] " + result);
        return result;
    }

    public static string Validate()
    {
        var failures = new List<string>();
        int slots = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Transform visual = prefab != null ? prefab.transform.Find("__AssetPackVisual") : null;
            if (visual == null) continue;

            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            foreach (Material material in renderer.sharedMaterials)
            {
                slots++;
                if (material == null || material.shader == null || !material.shader.isSupported ||
                    material.shader.name == "Hidden/InternalErrorShader")
                    failures.Add($"{path}: {renderer.name} -> {(material == null ? "NULL" : material.name)}");
            }
        }

        if (failures.Count > 0)
            throw new InvalidOperationException($"{failures.Count}/{slots} broken material slots:\n" + string.Join("\n", failures));

        return $"Validated {slots} visual material slots; all shaders are supported.";
    }

    private static Material CreateOrUpdateMaterial(Material source, string key, bool particle)
    {
        string safeName = source != null ? Sanitize(source.name) : "MissingMaterial";
        string path = $"{OutputFolder}/{safeName}_{key}.mat";
        Material target = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find(particle
            ? "Universal Render Pipeline/Particles/Unlit"
            : "Universal Render Pipeline/Lit");
        if (shader == null) throw new InvalidOperationException("Required URP shader was not found.");

        if (target == null)
        {
            target = new Material(shader) { name = safeName + "_URP" };
            AssetDatabase.CreateAsset(target, path);
        }
        else target.shader = shader;

        if (source != null) CopySavedProperties(source, target, particle);
        EditorUtility.SetDirty(target);
        return target;
    }

    private static void CopySavedProperties(Material source, Material target, bool particle)
    {
        SerializedObject serialized = new SerializedObject(source);
        Texture main = FindTexture(serialized, "_BaseMap", "_MainTex", "_DiffuseMap", "_DetailMap");
        Texture normal = FindTexture(serialized, "_BumpMap", "_NormalMap");
        Texture emissionMap = FindTexture(serialized, "_EmissionMap", "_EmissionTexture");
        Color color = FindColor(serialized, Color.white, "_BaseColor", "_Color", "_MaskColor");
        Color emission = FindColor(serialized, Color.black, "_EmissionColor", "_EmissionColour", "_Emission");
        float metallic = FindFloat(serialized, 0f, "_Metallic");
        float smoothness = FindFloat(serialized, float.NaN, "_Smoothness", "_Glossiness", "_Gloss");
        if (float.IsNaN(smoothness)) smoothness = 1f - FindFloat(serialized, 0.7f, "_Roughness");

        if (target.HasProperty("_BaseMap")) target.SetTexture("_BaseMap", main);
        if (target.HasProperty("_MainTex")) target.SetTexture("_MainTex", main);
        if (target.HasProperty("_BaseColor")) target.SetColor("_BaseColor", color);
        if (target.HasProperty("_Color")) target.SetColor("_Color", color);
        if (target.HasProperty("_BumpMap") && normal != null)
        {
            target.SetTexture("_BumpMap", normal);
            target.EnableKeyword("_NORMALMAP");
        }
        if (target.HasProperty("_Metallic")) target.SetFloat("_Metallic", Mathf.Clamp01(metallic));
        if (target.HasProperty("_Smoothness")) target.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
        if (target.HasProperty("_EmissionColor") && emission.maxColorComponent > 0.001f)
        {
            target.SetColor("_EmissionColor", emission);
            if (emissionMap != null && target.HasProperty("_EmissionMap")) target.SetTexture("_EmissionMap", emissionMap);
            target.EnableKeyword("_EMISSION");
            target.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        bool transparent = particle || source.name.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           source.name.IndexOf("glow", StringComparison.OrdinalIgnoreCase) >= 0 || color.a < 0.999f;
        if (transparent) SetTransparent(target);
    }

    private static void SetTransparent(Material material)
    {
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        material.SetOverrideTag("RenderType", "Transparent");
    }

    private static Texture FindTexture(SerializedObject serialized, params string[] names)
    {
        SerializedProperty array = serialized.FindProperty("m_SavedProperties.m_TexEnvs");
        if (array == null) return null;
        foreach (string name in names)
        for (int i = 0; i < array.arraySize; i++)
        {
            SerializedProperty item = array.GetArrayElementAtIndex(i);
            if (item.FindPropertyRelative("first").stringValue != name) continue;
            return item.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
        }
        return null;
    }

    private static Color FindColor(SerializedObject serialized, Color fallback, params string[] names)
    {
        SerializedProperty array = serialized.FindProperty("m_SavedProperties.m_Colors");
        if (array == null) return fallback;
        foreach (string name in names)
        for (int i = 0; i < array.arraySize; i++)
        {
            SerializedProperty item = array.GetArrayElementAtIndex(i);
            if (item.FindPropertyRelative("first").stringValue == name)
                return item.FindPropertyRelative("second").colorValue;
        }
        return fallback;
    }

    private static float FindFloat(SerializedObject serialized, float fallback, params string[] names)
    {
        SerializedProperty array = serialized.FindProperty("m_SavedProperties.m_Floats");
        if (array == null) return fallback;
        foreach (string name in names)
        for (int i = 0; i < array.arraySize; i++)
        {
            SerializedProperty item = array.GetArrayElementAtIndex(i);
            if (item.FindPropertyRelative("first").stringValue == name)
                return item.FindPropertyRelative("second").floatValue;
        }
        return fallback;
    }

    private static string Sanitize(string value)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars()) value = value.Replace(invalid, '_');
        return value.Replace(' ', '_');
    }

    private static void EnsureFolder(string path)
    {
        string current = "Assets";
        foreach (string part in path.Substring("Assets/".Length).Split('/'))
        {
            string next = current + "/" + part;
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, part);
            current = next;
        }
    }
}
