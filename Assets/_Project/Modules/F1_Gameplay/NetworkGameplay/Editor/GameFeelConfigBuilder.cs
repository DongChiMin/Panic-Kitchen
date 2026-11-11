// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.IO;
using PanicKitchen.Feel;
using UnityEditor;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay.EditorTools
{
    /// <summary>
    /// Dựng (idempotent) Assets/Resources/GameFeelConfig.asset: map FeelEvent → SFX/VFX của asset Overcooked.
    /// Menu: PanicKitchen/Game Feel/Build Config. Chỉnh bảng cue trong file này rồi chạy lại.
    /// </summary>
    public static class GameFeelConfigBuilder
    {
        const string OC = "Assets/Overcooked2_SelectedAssets";
        const string ConfigPath = "Assets/Resources/GameFeelConfig.asset";

        [MenuItem("PanicKitchen/Game Feel/Build Config")]
        public static void Build()
        {
            Directory.CreateDirectory("Assets/Resources");
            var config = AssetDatabase.LoadAssetAtPath<GameFeelConfigSO>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameFeelConfigSO>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            config.cues = new List<FeelCue>
            {
                Cue("Chop", FeelEvent.ChopStart, 0.9f, Clips("KnifeChop"), Vfx("PFX_chop_01", 1.2f), FeelEvent.ChopStop, 0.42f),
                Cue("WashLoop", FeelEvent.WashStart, 0.7f, Clips("Washing1"), null, FeelEvent.WashStop, 1.3f),
                Cue("PlateWashed", FeelEvent.PlateWashed, 0.8f, Clips("WashedPlate"), null),
                Cue("CookStart", FeelEvent.CookStart, 0.7f, Clips("PanSizzleStart"), null),
                Cue("CookLoop", FeelEvent.CookStart, 0.5f, Clips("PanSizzle"), null, FeelEvent.CookStop, 3f),
                Cue("CookDone", FeelEvent.CookDone, 0.8f, Clips("Tutorial_Pop_In"), Vfx("PFX_CookDonePuff", 1.2f)),
                Cue("CookWarning", FeelEvent.CookWarning, 0.55f, Clips("CookingWarning"), null, FeelEvent.CookWarningStop, 0.7f),
                Cue("CookBurnt", FeelEvent.CookBurnt, 0.8f, Clips("FryingPanSizzleStop"), Vfx("PFX_BurntSmoke", 4.5f)),
                Cue("FireOn", FeelEvent.FireOn, 0.6f, Clips("FireIgnition"), null),
                Cue("PickUp", FeelEvent.PickUp, 0.6f, Clips("AddIngredient_01", "AddIngredient_02"), null),
                Cue("PutDown", FeelEvent.PutDown, 0.6f, Clips("AddIngredient_04", "AddIngredient_05"), null),
                Cue("TimerTick", FeelEvent.TimerTick, 0.7f, Clips("LevelTimerBeep"), null),
                Cue("CountdownTick", FeelEvent.CountdownTick, 0.8f, Clips("LevelReady_01"), null),
                Cue("LevelGo", FeelEvent.LevelGo, 0.9f, Clips("LevelGo"), null),
                Cue("StarEarned", FeelEvent.StarEarned, 0.9f, Clips("RoundResults_Star_01", "RoundResults_Star_02", "RoundResults_Star_03"), null, bySource: true),
                Cue("OrderSpawned", FeelEvent.OrderSpawned, 0.7f, Clips("ServiceBell"), null),
                Cue("OrderDelivered", FeelEvent.OrderDelivered, 0.9f, Clips("AddIngredient_03"), Vfx("PFX_Delivery", 2f)),
                Cue("OrderWrong", FeelEvent.OrderWrong, 0.9f, Clips("CookingWarning"), Vfx("PFX_Cursing", 1.5f)),
                Cue("OrderExpired", FeelEvent.OrderExpired, 0.8f, Clips("TimerShake_01"), null),
            };

            config.footsteps = Clips("Step_01", "Step_02", "Step_03", "Step_04", "Step_05", "Step_06");
            config.runPuffPrefab = Vfx("PFX_RunningPuff", 1.2f)?.prefab;

            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            int missingClips = 0, missingVfx = 0;
            foreach (FeelCue cue in config.cues)
            {
                if (cue.clips == null || cue.clips.Length == 0) missingClips++;
            }
            Debug.Log($"[GameFeelConfigBuilder] {config.cues.Count} cue, {config.footsteps.Length} bước chân. Cue thiếu clip: {missingClips}. Thiếu VFX: {missingVfx} (xem warning phía trên nếu có).");
        }

        struct VfxRef
        {
            public GameObject prefab;
            public float lifetime;
        }

        static FeelCue Cue(string name, FeelEvent trigger, float volume, AudioClip[] clips, VfxRef? vfx,
            FeelEvent stop = default, float interval = 0f, bool bySource = false)
        {
            var cue = new FeelCue
            {
                name = name,
                trigger = trigger,
                volume = volume,
                clips = clips,
                clipBySourceId = bySource,
                repeatUntilStop = interval > 0f,
                stopTrigger = stop,
                repeatInterval = interval > 0f ? interval : 0.5f,
            };
            if (vfx.HasValue && vfx.Value.prefab != null)
            {
                cue.vfxPrefab = vfx.Value.prefab;
                cue.vfxLifetime = vfx.Value.lifetime;
            }
            return cue;
        }

        static AudioClip[] Clips(params string[] names)
        {
            var list = new List<AudioClip>();
            foreach (string n in names)
            {
                AudioClip clip = FindAsset<AudioClip>(n);
                if (clip != null) list.Add(clip);
                else Debug.LogWarning($"[GameFeelConfigBuilder] Không thấy AudioClip '{n}'.");
            }
            return list.ToArray();
        }

        static VfxRef? Vfx(string name, float lifetime)
        {
            GameObject prefab = FindAsset<GameObject>(name, "t:Prefab");
            if (prefab == null)
            {
                Debug.LogWarning($"[GameFeelConfigBuilder] Không thấy VFX prefab '{name}'.");
                return null;
            }
            return new VfxRef { prefab = prefab, lifetime = lifetime };
        }

        static T FindAsset<T>(string name, string typeFilter = "t:AudioClip") where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " " + typeFilter, new[] { OC, PotBurnSetup.VfxDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<T>(path);
            }
            return null;
        }
    }
}
