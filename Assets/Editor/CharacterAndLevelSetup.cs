#if UNITY_EDITOR
using System;
using System.Linq;
using PanicKitchen.Menu.Presentation;
using PanicKitchen.Menu.Runtime;
using PanicKitchen.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
public static class CharacterAndLevelSetup
{
    private const string LevelPrefabPath = "Assets/_Menu/Prefabs/LevelSelect/LevelSelectPanel.prefab";
    private const string CharacterPanelPath = "Assets/_Menu/Prefabs/CharacterSelect/CharacterSelectPanel.prefab";
    private const string PlayerPrefabPath = "Assets/_Project/Modules/F2_RuntimeEntities/Player/Prefab/Player.prefab";
    private const string ChefPrefabPath = "Assets/_Shared/Characters/Prefabs/Chef_Visual.prefab";
    private const string ElfPrefabPath = "Assets/_Shared/Characters/Prefabs/Elf_Visual.prefab";
    private const string ControllerPath = "Assets/_Shared/Characters/Animations/Controllers/AC_Character.controller";
    private const string SessionKey = "PanicKitchen.CharacterAndLevelSetup.Applied.v1";

    static CharacterAndLevelSetup()
    {
        EditorApplication.delayCall += ApplyOnce;
        EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        EditorApplication.update += ApplyWhenReady;
    }

    private static void ApplyWhenReady()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(SessionKey, false)) return;
        EditorApplication.update -= ApplyWhenReady;
        ApplyOnce();
    }

    private static void HandlePlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += ApplyOnce;
    }

    private static void ApplyOnce()
    {
        if (SessionState.GetBool(SessionKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetBool(SessionKey, true);
        Apply();
    }

    [MenuItem("Panic Kitchen/Setup Character And Level UI")]
    public static void Apply()
    {
        RemoveLevelDetails();
        ConfigureLobbyCharacterSize();
        ConfigureGameplayPlayer();
        ConfigureAnimator();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CharacterAndLevelSetup] Prefabs and character animations configured.");
    }

    private static void RemoveLevelDetails()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(LevelPrefabPath);
        try
        {
            Transform details = FindDeep(root.transform, "SelectedLevelDetails");
            if (details != null) UnityEngine.Object.DestroyImmediate(details.gameObject);

            RectTransform panel = FindDeep(root.transform, "Panel") as RectTransform;
            if (panel != null) panel.sizeDelta = new Vector2(1180f, 830f);

            RectTransform grid = FindDeep(root.transform, "LevelGrid") as RectTransform;
            if (grid != null)
            {
                grid.anchoredPosition = new Vector2(0f, -10f);
                grid.sizeDelta = new Vector2(930f, 510f);
            }

            MoveX(root.transform, "ChapterTitle", 0f);
            MoveX(root.transform, "PageIndicator", 0f);
            MoveX(root.transform, "Btn_Back", -430f);
            MoveX(root.transform, "Btn_Confirm", 0f);
            MoveX(root.transform, "Btn_Next", 430f);
            MoveX(root.transform, "Btn_Close", 545f);

            LevelListView view = root.GetComponent<LevelListView>();
            if (view != null)
            {
                SerializedObject serializedView = new SerializedObject(view);
                ClearReference(serializedView, "selectedLevelName");
                ClearReference(serializedView, "selectedThumbnail");
                ClearReference(serializedView, "selectedDuration");
                SerializedProperty scores = serializedView.FindProperty("selectedStarScores");
                if (scores != null) scores.arraySize = 0;
                serializedView.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, LevelPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureLobbyCharacterSize()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(CharacterPanelPath);
        try
        {
            LobbyCharacterVisualManager manager = root.GetComponent<LobbyCharacterVisualManager>();
            if (manager != null)
            {
                SerializedObject serializedManager = new SerializedObject(manager);
                SerializedProperty height = serializedManager.FindProperty("_characterDisplayHeight");
                if (height != null) height.floatValue = 3.2f;
                serializedManager.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(root, CharacterPanelPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureGameplayPlayer()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            PlayerSkin skin = root.GetComponent<PlayerSkin>();
            if (skin == null) throw new InvalidOperationException("PlayerSkin is missing from Player.prefab.");

            Transform visualsRoot = root.transform.Find("CharacterVisuals");
            if (visualsRoot == null)
            {
                GameObject container = new GameObject("CharacterVisuals");
                container.transform.SetParent(root.transform, false);
                visualsRoot = container.transform;
            }

            while (visualsRoot.childCount > 0)
                UnityEngine.Object.DestroyImmediate(visualsRoot.GetChild(0).gameObject);

            GameObject[] sourcePrefabs =
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(ChefPrefabPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(ElfPrefabPath)
            };
            GameObject[] visuals = new GameObject[sourcePrefabs.Length];
            for (int i = 0; i < sourcePrefabs.Length; i++)
            {
                if (sourcePrefabs[i] == null) throw new InvalidOperationException($"Missing character prefab at index {i}.");
                visuals[i] = (GameObject)PrefabUtility.InstantiatePrefab(sourcePrefabs[i], visualsRoot);
                visuals[i].transform.localPosition = Vector3.zero;
                visuals[i].transform.localRotation = Quaternion.identity;
                visuals[i].transform.localScale = Vector3.one;
                visuals[i].SetActive(i == 0);
            }

            SerializedObject serializedSkin = new SerializedObject(skin);
            SerializedProperty visualArray = serializedSkin.FindProperty("_characterVisuals");
            visualArray.arraySize = visuals.Length;
            for (int i = 0; i < visuals.Length; i++)
                visualArray.GetArrayElementAtIndex(i).objectReferenceValue = visuals[i];
            serializedSkin.FindProperty("_characterDisplayHeight").floatValue = 2.2f;
            serializedSkin.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureAnimator()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) throw new InvalidOperationException("AC_Character.controller was not found.");

        EnsureParameter(controller, "Speed", AnimatorControllerParameterType.Float);
        EnsureParameter(controller, "IsCarrying", AnimatorControllerParameterType.Bool);
        EnsureParameter(controller, "IsInteracting", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states.ToArray()) machine.RemoveState(child.state);
        foreach (AnimatorStateTransition transition in machine.anyStateTransitions.ToArray()) machine.RemoveAnyStateTransition(transition);

        AnimatorState idle = AddState(machine, "Idle", "Assets/_Shared/Characters/Animations/Clips/Common/Idle.fbx", new Vector3(250, 50));
        AnimatorState running = AddState(machine, "Running", "Assets/_Shared/Characters/Animations/Clips/Common/Running.fbx", new Vector3(500, 50));
        AnimatorState carryingIdle = AddState(machine, "Carrying Idle", "Assets/_Shared/Characters/Animations/Clips/Common/Carrying.fbx", new Vector3(250, 250));
        AnimatorState carryingRun = AddState(machine, "Carrying Run", "Assets/_Shared/Characters/Animations/Clips/Common/Carrying.fbx", new Vector3(500, 250));
        AnimatorState interacting = AddState(machine, "Interaction / Chopping", "Assets/_Shared/Characters/Animations/Clips/Common/Interaction.fbx", new Vector3(750, 150));
        machine.defaultState = idle;

        AddTransition(idle, running, "Speed", AnimatorConditionMode.Greater, 0.1f);
        AddTransition(running, idle, "Speed", AnimatorConditionMode.Less, 0.1f);
        AddTransition(idle, carryingIdle, "IsCarrying", AnimatorConditionMode.If, 0f);
        AddTransition(running, carryingRun, "IsCarrying", AnimatorConditionMode.If, 0f);
        AddTransition(carryingIdle, idle, "IsCarrying", AnimatorConditionMode.IfNot, 0f);
        AddTransition(carryingRun, running, "IsCarrying", AnimatorConditionMode.IfNot, 0f);
        AddTransition(carryingIdle, carryingRun, "Speed", AnimatorConditionMode.Greater, 0.1f);
        AddTransition(carryingRun, carryingIdle, "Speed", AnimatorConditionMode.Less, 0.1f);

        AnimatorStateTransition toInteraction = machine.AddAnyStateTransition(interacting);
        ConfigureTransition(toInteraction);
        toInteraction.AddCondition(AnimatorConditionMode.If, 0f, "IsInteracting");
        AnimatorStateTransition leaveInteraction = interacting.AddTransition(idle);
        ConfigureTransition(leaveInteraction);
        leaveInteraction.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsInteracting");

        EditorUtility.SetDirty(controller);
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, string clipPath, Vector3 position)
    {
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(clipPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(candidate => !candidate.name.StartsWith("__preview__", StringComparison.Ordinal));
        if (clip == null) throw new InvalidOperationException($"No animation clip found in {clipPath}.");
        AnimatorState state = machine.AddState(name, position);
        state.motion = clip;
        return state;
    }

    private static void EnsureParameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        if (controller.parameters.Any(parameter => parameter.name == name)) return;
        controller.AddParameter(name, type);
    }

    private static void AddTransition(AnimatorState source, AnimatorState destination, string parameter, AnimatorConditionMode mode, float threshold)
    {
        AnimatorStateTransition transition = source.AddTransition(destination);
        ConfigureTransition(transition);
        transition.AddCondition(mode, threshold, parameter);
    }

    private static void ConfigureTransition(AnimatorStateTransition transition)
    {
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = 0.1f;
    }

    private static void ClearReference(SerializedObject target, string propertyName)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        if (property != null) property.objectReferenceValue = null;
    }

    private static void MoveX(Transform root, string name, float x)
    {
        RectTransform rect = FindDeep(root, name) as RectTransform;
        if (rect != null) rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform child in root)
        {
            Transform result = FindDeep(child, name);
            if (result != null) return result;
        }
        return null;
    }
}
#endif
