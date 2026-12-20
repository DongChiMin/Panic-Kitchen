// Thuộc Assembly: PanicKitchen.Network.Gameplay.Editor
using System.Collections.Generic;
using System.Linq;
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

            AudioClip fireLoop = Clips("FireLoop").FirstOrDefault();
            float fireLoopLength = fireLoop != null ? fireLoop.length : 4f;

            // Bảng chọn âm thanh (đã chốt qua Docs/audio-picker.html). Không có clip = chỉ VFX / không phát gì.
            // spatial=true → 3D theo vị trí trạm; false → 2D (nhịp màn chơi, UI).
            config.cues = new List<FeelCue>
            {
                // Trạm bếp (3D)
                // Bắn đúng khung hình dao chạm thớt (AudioTrigger "Chop" trong clip New_Chef@Chop), không lặp theo timer
                Cue("Chop", FeelEvent.ChopHit, 0.9f, Clips("KnifeChop"), Vfx("PFX_chop_01", 1.2f), spatial: true),
                // Mỗi vòng tay trong clip New_Chef@Wash (AudioTrigger "WashingSplash")
                Cue("WashSplash", FeelEvent.WashSplash, 0.7f, Clips("Washing1", "Washing2", "Washing3", "Washing4"), null, spatial: true),
                Cue("PlateWashed", FeelEvent.PlateWashed, 0.8f, Clips("WashedPlate"), null, spatial: true),
                Cue("CookStart", FeelEvent.CookStart, 0.7f, Clips("PanSizzleStart"), null, spatial: true),
                Cue("CookLoop", FeelEvent.CookStart, 0.5f, Clips("PanSizzle"), null, FeelEvent.CookStop, 3f, spatial: true),
                Cue("CookDone", FeelEvent.CookDone, 0.6f, Clips("PK_CookDone"), Vfx("PFX_CookDonePuff", 1.2f), spatial: true),
                Cue("PotPour", FeelEvent.PotPour, 0.8f, Clips("PK_PotPour"), null, spatial: true),
                // Mỗi nhịp đập của icon cảnh báo (PotCookLogic.AnimateWarning) — nhịp tăng dần theo icon
                Cue("CookWarning", FeelEvent.CookWarningBeat, 0.7f, Clips("CookingWarning"), null, spatial: true),
                Cue("CookBurnt", FeelEvent.CookBurnt, 0.8f, Clips("FireIgnition1", "FireIgnition2", "FireIgnition3"), Vfx("PFX_BurntSmoke", 4.5f), spatial: true),
                Cue("FireOn", FeelEvent.FireOn, 0.6f, Clips("FireLoopStart"), null, spatial: true),
                Cue("FireLoop", FeelEvent.FireOn, 0.5f, Clips("FireLoop"), null, FeelEvent.FireOff, fireLoopLength, spatial: true),
                Cue("FireOff", FeelEvent.FireOff, 0.6f, Clips("FireLoopStop"), null, spatial: true),
                Cue("TrashItem", FeelEvent.TrashItem, 0.8f, Clips("TrashCan"), null, spatial: true),

                // Người chơi
                Cue("PickUp", FeelEvent.PickUp, 0.6f, Clips("Item_PickUp_01", "Item_PickUp_02", "Item_PickUp_03", "Item_PickUp_04", "Item_PickUp_05"), null, spatial: true),
                Cue("PutDown", FeelEvent.PutDown, 0.6f, Clips("Item_PutDown_01", "Item_PutDown_02", "Item_PutDown_03", "Item_PutDown_04", "Item_PutDown_05"), null, spatial: true),
                Cue("Dash", FeelEvent.Dash, 0.2f, Clips("Dash1", "Dash2", "Dash3", "Dash4", "Dash5", "Dash6", "Dash7", "Dash8", "Dash9"), null, spatial: true),

                // Đơn hàng (giao đúng / đơn mới: không âm, chỉ VFX)
                Cue("OrderDelivered", FeelEvent.OrderDelivered, 0.9f, Clips("SuccessfulDelivery"), Vfx("PFX_Delivery", 2f)),
                Cue("OrderWrong", FeelEvent.OrderWrong, 0.8f, Clips("RecipeTimeout"), Vfx("PFX_Cursing", 1.5f), pitch: new Vector2(0.78f, 0.82f)),
                Cue("OrderExpired", FeelEvent.OrderExpired, 0.8f, Clips("RecipeTimeout"), null),

                // Nhịp màn chơi (2D)
                // 3-2-1 dùng cùng một tiếng đếm; nhịp cuối (GO) tăng pitch
                Cue("CountdownTick", FeelEvent.CountdownTick, 0.8f, Clips("PK_CountdownTick"), null),
                Cue("LevelGo", FeelEvent.LevelGo, 1f, Clips("PK_LevelGo"), null),
                Cue("TimerTick", FeelEvent.TimerTick, 0.7f, Clips("LevelTimerBeep"), null),
                Cue("LevelEnding", FeelEvent.LevelEnding, 0.8f, Clips("30SecondsGone"), null),
                Cue("TimeUp", FeelEvent.TimeUp, 0.9f, Clips("TimesUpSting"), null),
                Cue("StarEarned", FeelEvent.StarEarned, 0.9f, Clips("RoundResults_Star_01", "RoundResults_Star_02", "RoundResults_Star_03"), null, bySource: true),
            };

            config.footsteps = Clips("Step_01", "Step_02", "Step_03", "Step_04", "Step_05", "Step_06");
            // Có 2 file cùng tên: bản trong effects/apocalypse chỉ 1,1s (lặp nghe như vọng) → chọn đích danh bản 22,8s
            var ambience = AssetDatabase.LoadAssetAtPath<AudioClip>(OC + "/00_Shared/Audio/audio/overcooked_legacy/effects/RestaurantAmbience.ogg");
            config.ambienceClips = ambience != null ? new[] { ambience } : Clips("RestaurantAmbience");
            config.ambienceVolume = 0.12f;
            config.sfxGroup = FindMixerGroup("SFX");
            config.ambienceGroup = FindMixerGroup("Ambience");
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
            FeelEvent stop = default, float interval = 0f, bool bySource = false, bool spatial = false, Vector2? pitch = null)
        {
            var cue = new FeelCue
            {
                name = name,
                trigger = trigger,
                volume = volume,
                clips = clips,
                clipBySourceId = bySource,
                spatial = spatial,
                pitchRange = pitch ?? new Vector2(0.96f, 1.04f),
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

        const string ProjectMixerPath = "Assets/_Shared/Audio/PanicKitchenMain.mixer";
        const string FallbackMixerPath = OC + "/00_Shared/Audio/audio/overcooked_legacy/Main.mixer";

        /// <summary>Tìm AudioMixerGroup theo tên trong mixer của dự án (fallback: Main.mixer của Overcooked).</summary>
        static UnityEngine.Audio.AudioMixerGroup FindMixerGroup(string groupName)
        {
            foreach (string path in new[] { ProjectMixerPath, FallbackMixerPath })
            {
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (asset is UnityEngine.Audio.AudioMixerGroup group && group.name == groupName) return group;
                }
            }
            return null;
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
            foreach (string guid in AssetDatabase.FindAssets(name + " " + typeFilter, new[] { OC, PotBurnSetup.VfxDir, "Assets/_Shared/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<T>(path);
            }
            return null;
        }
    }
}
