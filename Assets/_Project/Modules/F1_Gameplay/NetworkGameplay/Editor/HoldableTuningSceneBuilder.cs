using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Menu <c>PanicKitchen/Holdables/Build Tuning Scene</c>: dựng scene <c>Holdable_Tuning</c> có mỗi holdable
    /// (nguyên liệu, đĩa, nồi, chảo...) đặt ĐÚNG tại HoldPoint của một nhân vật đang ở pose "Carrying Idle", camera
    /// cùng góc với gameplay. Mỗi item là một PREFAB INSTANCE nên chỉnh child visual (vị trí / xoay / scale) rồi
    /// Overrides ▸ Apply to Prefab là lưu thẳng vào prefab.
    ///
    /// Lưu ý khi chỉnh: chỉ chỉnh child visual (vd. __AssetPackVisual / __KayKitVisual), KHÔNG chỉnh root của item
    /// (root nằm đúng tại HoldPoint, ghi đè root không được apply vào prefab).
    /// </summary>
    public static class HoldableTuningSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Holdable_Tuning.unity";
        private const string HoldablesFolder = "Assets/_Project/Modules/F2_RuntimeEntities/Holdables";
        private const string PlayerPrefabPath = "Assets/_Project/Modules/F2_RuntimeEntities/Player/Prefab/Player.prefab";
        private const int Columns = 7;
        private const float SpacingX = 3.2f;
        private const float SpacingZ = 3.6f;

        [MenuItem("PanicKitchen/Holdables/Build Tuning Scene")]
        public static void Build()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError("[HoldableTuning] Không tìm thấy Player.prefab: " + PlayerPrefabPath);
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Sàn + ánh sáng gần giống gameplay
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.position = new Vector3(10f, -0.02f, -4f);
            floor.transform.localScale = new Vector3(4f, 1f, 3f);
            SetFloorColor(floor);

            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(50f, 330f, 0f);
                sun.color = new Color(1f, 0.93f, 0.8f);
                sun.intensity = 1.1f;
                sun.shadows = LightShadows.Soft;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.72f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.55f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.34f, 0.3f);

            // Camera cùng góc gameplay (cao, pitch 58°, FOV 45)
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(10f, 15.5f, -14f);
                cam.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
                cam.fieldOfView = 45f;
            }

            GameObject root = new GameObject("HoldableTuning");
            List<GameObject> items = CollectHoldables();

            int index = 0;
            foreach (GameObject itemPrefab in items)
            {
                int col = index % Columns;
                int row = index / Columns;
                Vector3 position = new Vector3(col * SpacingX, 0f, -row * SpacingZ);

                GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, root.transform);
                player.name = "Hold_" + itemPrefab.name;
                player.transform.position = position;
                player.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // mặt về phía camera

                PoseAsCarrying(player);
                HideNonVisualHelpers(player);

                Transform holdPoint = player.transform.Find("HoldPoint");
                GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(itemPrefab, holdPoint != null ? holdPoint : player.transform);
                item.name = itemPrefab.name;
                item.transform.localPosition = Vector3.zero;
                item.transform.localRotation = Quaternion.identity;
                index++;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = root;
            Debug.Log($"[HoldableTuning] Đã dựng {index} holdable vào {ScenePath}. Chỉnh child visual của từng item rồi Overrides ▸ Apply to Prefab.");
        }

        private static List<GameObject> CollectHoldables()
        {
            var list = new List<GameObject>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { HoldablesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Root/") || path.Contains("Placeholder")) continue;
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null) list.Add(prefab);
            }
            return list;
        }

        // Lấy clip của state "Carrying Idle" và sample vào bộ xương để scene hiện đúng tư thế cầm (không cần Play).
        private static void PoseAsCarrying(GameObject player)
        {
            foreach (Animator animator in player.GetComponentsInChildren<Animator>(false))
            {
                var controller = animator.runtimeAnimatorController as AnimatorController;
                if (controller == null) continue;

                foreach (AnimatorControllerLayer layer in controller.layers)
                {
                    foreach (ChildAnimatorState state in layer.stateMachine.states)
                    {
                        if (state.state.name != "Carrying Idle") continue;
                        if (state.state.motion is AnimationClip clip)
                        {
                            clip.SampleAnimation(animator.gameObject, 0f);
                            return;
                        }
                    }
                }
            }
        }

        // Ẩn bong bóng emote / vòng chỉ để không che item khi chỉnh.
        private static void HideNonVisualHelpers(GameObject player)
        {
            Transform bubble = player.transform.Find("EmoteBubble");
            if (bubble != null) bubble.gameObject.SetActive(false);
        }

        private static void SetFloorColor(GameObject floor)
        {
            Renderer renderer = floor.GetComponent<Renderer>();
            if (renderer == null) return;
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = new Color(0.55f, 0.52f, 0.48f);
            renderer.sharedMaterial = material;
        }
    }
}
