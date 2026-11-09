// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    internal static class LevelEditorMenu
    {
        private const string ScenePath = "Assets/_Project/Scenes/LevelEditor_Scene.unity";

        [MenuItem("PanicKitchen/Level Editor/Mở và chạy", false, 1)]
        private static void OpenAndPlay()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!File.Exists(ScenePath)) CreateScene();
            else EditorSceneManager.OpenScene(ScenePath);

            EditorApplication.isPlaying = true;
        }

        [MenuItem("PanicKitchen/Level Editor/Tạo lại scene", false, 2)]
        private static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("LevelEditor").AddComponent<LevelEditorController>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[LevelEditor] Đã tạo {ScenePath}. Mở scene rồi bấm Play (hoặc menu PanicKitchen/Level Editor/Mở và chạy).");
        }
    }
}
