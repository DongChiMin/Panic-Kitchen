using System;
using System.Collections.Generic;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using PanicKitchen.Network.Gameplay.EditorTools;
using PanicKitchen.Stations;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildIngredientCrateVariants
{
    private const string BasePrefab = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/IngredientCrate/Prefab/IngredientCrate.prefab";
    private const string OutputFolder = "Assets/_Project/Modules/F2_RuntimeEntities/Stations/IngredientCrate/Prefab/Variants";
    private const string LayoutPath = "Assets/_Project/Modules/F3_ItemData/Data/Level/Prefab/Layout_Tutorial.prefab";

    private sealed class Entry
    {
        public string Name;
        public string IngredientPath;
        public string IconPath;
        public string AnchorName;
    }

    public static string Run()
    {
        EnsureFolder(OutputFolder);
        var entries = new[]
        {
            new Entry { Name = "IngredientCrate_Tomato", IngredientPath = "Assets/_Project/Modules/F3_ItemData/Data/Ingredient/Tomato.asset", IconPath = "Assets/AssetPackGame/gui/icons/ingredients/Tomato_Icon.asset", AnchorName = "IngredientCrate_Tomato" },
            new Entry { Name = "IngredientCrate_Carrot", IngredientPath = "Assets/_Project/Modules/F3_ItemData/Data/Ingredient/Carrot.asset", IconPath = "Assets/AssetPackGame/gui/icons/ingredients/Carrot_Icon.asset", AnchorName = "IngredientCrate_Carrot" },
            new Entry { Name = "IngredientCrate_Cabbage", IngredientPath = "Assets/_Project/Modules/F3_ItemData/Data/Ingredient/Cabbage.asset", IconPath = "Assets/AssetPackGame/gui/icons/ingredients/Lettuce_Icon.asset", AnchorName = "IngredientCrate" }
        };

        var variants = new Dictionary<string, NetworkObject>();
        foreach (Entry entry in entries)
        {
            string path = $"{OutputFolder}/{entry.Name}.prefab";
            EnsureVariantExists(path);
            ConfigureVariant(path, entry);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException($"Could not load generated prefab: {path}");
            NetworkObject networkObject = prefab.GetComponent<NetworkObject>();
            if (networkObject == null) throw new InvalidOperationException($"Generated prefab has no NetworkObject: {path}");
            if (!NetworkPrefabRegistration.EnsureRegistered(prefab, out string message))
                throw new InvalidOperationException($"Could not register {entry.Name}: {message}");
            variants[entry.AnchorName] = networkObject;
        }

        ConfigureLayout(entries, variants);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        string result = "Created and registered Tomato, Carrot and Cabbage crate prefabs; assigned them to Layout_Tutorial anchors.";
        Debug.Log("[IngredientCrates] " + result);
        return result;
    }

    public static string Validate()
    {
        var failures = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { OutputFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            IngredientCrate crate = prefab != null ? prefab.GetComponent<IngredientCrate>() : null;
            IngredientCrateIcon icon = prefab != null ? prefab.GetComponent<IngredientCrateIcon>() : null;
            SpriteRenderer sprite = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (crate == null || crate.IngredientData == null || icon == null || sprite == null || sprite.sprite == null ||
                !AssetDatabase.GetAssetPath(sprite.sprite).StartsWith("Assets/AssetPackGame/gui/icons/ingredients/", StringComparison.Ordinal))
                failures.Add(path);
            if (prefab != null && NetworkPrefabRegistration.FindListsContaining(prefab).Count == 0)
                failures.Add(path + " (not network registered)");
        }

        GameObject layout = AssetDatabase.LoadAssetAtPath<GameObject>(LayoutPath);
        foreach (LevelAnchor anchor in layout.GetComponentsInChildren<LevelAnchor>(true))
        {
            if (!anchor.name.StartsWith("IngredientCrate", StringComparison.Ordinal)) continue;
            if (anchor.StationPrefab == null || !AssetDatabase.GetAssetPath(anchor.StationPrefab).StartsWith(OutputFolder, StringComparison.Ordinal))
                failures.Add("Layout anchor not assigned: " + anchor.name);
        }

        if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n", failures));
        return "Validated three ingredient crate variants, icons, network registration and level anchor assignments.";
    }

    private static void EnsureVariantExists(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefab);
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, preview);
            PrefabUtility.SaveAsPrefabAsset(instance, path);
            UnityEngine.Object.DestroyImmediate(instance);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static void ConfigureVariant(string path, Entry entry)
    {
        IngredientSO ingredient = AssetDatabase.LoadAssetAtPath<IngredientSO>(entry.IngredientPath);
        if (ingredient == null) throw new InvalidOperationException("Missing ingredient: " + entry.IngredientPath);
        Sprite assetPackIcon = AssetDatabase.LoadAssetAtPath<Sprite>(entry.IconPath);
        if (assetPackIcon == null) throw new InvalidOperationException("Missing asset-pack icon: " + entry.IconPath);

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = entry.Name;
            IngredientCrate crate = root.GetComponent<IngredientCrate>();
            crate.ConfigureIngredient(ingredient);

            Transform iconTransform = root.transform.Find("__IngredientIcon");
            GameObject iconObject;
            if (iconTransform == null)
            {
                iconObject = new GameObject("__IngredientIcon", typeof(SpriteRenderer));
                iconObject.transform.SetParent(root.transform, false);
            }
            else iconObject = iconTransform.gameObject;

            iconObject.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            iconObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            iconObject.layer = root.layer;

            SpriteRenderer sprite = iconObject.GetComponent<SpriteRenderer>();
            sprite.sprite = assetPackIcon;
            sprite.color = Color.white;
            sprite.sortingOrder = 20;
            sprite.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sprite.receiveShadows = false;

            IngredientCrateIcon icon = root.GetComponent<IngredientCrateIcon>();
            if (icon == null) icon = root.AddComponent<IngredientCrateIcon>();
            icon.Configure(crate, sprite, assetPackIcon);

            Renderer visualRenderer = root.transform.Find("__AssetPackVisual")?.GetComponentInChildren<Renderer>(true);
            if (visualRenderer != null)
            {
                SerializedObject crateSerialized = new SerializedObject(crate);
                crateSerialized.FindProperty("_renderer").objectReferenceValue = visualRenderer;
                crateSerialized.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureLayout(Entry[] entries, Dictionary<string, NetworkObject> variants)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(LayoutPath);
        try
        {
            foreach (Entry entry in entries)
            {
                Transform anchorTransform = FindRecursive(root.transform, entry.AnchorName);
                if (anchorTransform == null) throw new InvalidOperationException("Missing layout anchor: " + entry.AnchorName);
                LevelAnchor anchor = anchorTransform.GetComponent<LevelAnchor>();
                if (anchor == null) throw new InvalidOperationException("Object has no LevelAnchor: " + entry.AnchorName);
                anchor.Configure(variants[entry.AnchorName], anchor.RotationOffset, entry.AnchorName);
                EditorUtility.SetDirty(anchor);
            }
            PrefabUtility.SaveAsPrefabAsset(root, LayoutPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Transform FindRecursive(Transform root, string name)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        return null;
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
