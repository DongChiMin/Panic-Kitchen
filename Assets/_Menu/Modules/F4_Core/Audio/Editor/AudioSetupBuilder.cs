#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using PanicKitchen.Feel;
using PanicKitchen.Menu.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace PanicKitchen.Menu.EditorTools
{
    /// <summary>
    /// Dựng (idempotent): AudioMixer dự án (Music / SFX / UI / Ambience) + Resources/UiSfxLibrary.asset
    /// theo bảng đã chọn ở Docs/audio-picker.html. Menu: PanicKitchen/Audio/Build All.
    /// </summary>
    public static class AudioSetupBuilder
    {
        const string OC = "Assets/Overcooked2_SelectedAssets/00_Shared/Audio/audio";
        const string UiDir = "Assets/_Shared/Audio/UI";
        public const string MixerPath = "Assets/_Shared/Audio/PanicKitchenMain.mixer";
        const string LibraryPath = "Assets/Resources/UiSfxLibrary.asset";
        static readonly string[] GroupNames = { "Music", "SFX", "UI", "Ambience" };

        [MenuItem("PanicKitchen/Audio/Build All (Mixer + UI Sfx + Game Feel)")]
        public static void BuildAll()
        {
            EnsureMixer();
            BuildUiLibrary();
            EditorApplication.ExecuteMenuItem("PanicKitchen/Game Feel/Build Config");
            AssetDatabase.SaveAssets();
        }

        [MenuItem("PanicKitchen/Audio/Build UI Sfx Library")]
        public static void BuildUiLibrary()
        {
            System.IO.Directory.CreateDirectory("Assets/Resources");
            var lib = AssetDatabase.LoadAssetAtPath<UiSfxLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<UiSfxLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }

            string ss = OC + "/overcooked_legacy/effects/levelspecific/startscreen/";
            lib.entries = new[]
            {
                Entry(UiSfx.Click, 0.8f, ss + "UI_Button_Drop.wav"),
                Entry(UiSfx.Back, 0.8f, UiDir + "/BLJ_UI_Button_Exit_01.ogg"),
                Entry(UiSfx.Hover, 0.45f, ss + "UI_Highlight.ogg"),
                Entry(UiSfx.ToastSuccess, 0.8f, UiDir + "/SFX_Balloon_Pop_Bling.ogg"),   // trước là BLJ_UI_NewEventPopup (1,33s, nghe như thưởng)
                Entry(UiSfx.ToastError, 0.8f, ss + "UI_Reject.ogg"),
                Entry(UiSfx.ConfirmImportant, 0.9f, ss + "UI_ChefSelected.ogg"),
                Entry(UiSfx.PlayerJoined, 0.8f, OC + "/overcooked2/effects/PlayerSpawn_01.ogg"),
                Entry(UiSfx.FriendNotify, 0.8f, ss + "UIPop_03.wav"),
                Entry(UiSfx.StartMatch, 0.9f, ss + "UI_Transition_In.ogg"),
                // Đợt 2 — clip gốc rất nhỏ nên phát chồng 2 lớp (≈ +6dB)
                Entry(UiSfx.PanelOpen, 1f, 2, UiDir + "/PopupAppear.ogg"),
                Entry(UiSfx.PanelClose, 1f, 2, UiDir + "/PopupDisappear.ogg"),
                Entry(UiSfx.PlayerLeft, 0.8f, UiDir + "/CardOut.ogg"),
                Entry(UiSfx.FriendAccepted, 0.8f, UiDir + "/SFX_Balloon_Pop_Bling.ogg"),
            };
            lib.music = new[]
            {
                Music(MusicCue.Menu, 0.6f, true, MusicDir + "/DecorationLoop.ogg"),   // dùng chung bài với Lobby (chuyển qua lại không phát lại)
                Music(MusicCue.Lobby, 0.6f, true, MusicDir + "/DecorationLoop.ogg"),
                Music(MusicCue.Gameplay, 0.45f, true, MusicDir + "/GameplayMusic_CityLiving.ogg"), // nhạc nền màn chơi (đổi file tại đây)
                Music(MusicCue.Summary, 0.7f, false, MusicDir + "/Summary_Victory.ogg"), // chạy một lần rồi chuyển sang loop bên dưới
            };
            // Tổng kết: LevelVictorySound xong thì lặp RoundResults
            lib.music[3].loopClip = Music(MusicCue.Summary, 0.7f, true, MusicDir + "/Summary_ResultsLoop.ogg").clips[0];
            lib.uiGroup = FindGroup("UI");
            lib.sfxGroup = FindGroup("SFX");
            lib.musicGroup = FindGroup("Music");

            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AudioSetupBuilder] UiSfxLibrary: {lib.entries.Length} mục. Mixer group UI={(lib.uiGroup != null ? "ok" : "THIẾU")}.");
        }

        const string MusicDir = "Assets/_Shared/Audio/Music";

        static MusicEntry Music(MusicCue id, float volume, bool loop, params string[] paths)
        {
            var clips = new List<AudioClip>();
            foreach (string path in paths)
            {
                // Nhạc: Streaming + Vorbis để không nạp cả bài vào RAM
                if (AssetImporter.GetAtPath(path) is AudioImporter importer)
                {
                    AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.Streaming;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) clips.Add(clip);
                else Debug.LogWarning($"[AudioSetupBuilder] Không thấy nhạc: {path}");
            }
            return new MusicEntry { id = id, clips = clips.ToArray(), volume = volume, loop = loop };
        }

        static UiSfxEntry Entry(UiSfx id, float volume, int layers, params string[] paths)
        {
            UiSfxEntry entry = Entry(id, volume, paths);
            entry.layers = layers;
            return entry;
        }

        static UiSfxEntry Entry(UiSfx id, float volume, params string[] paths)
        {
            var clips = new List<AudioClip>();
            foreach (string path in paths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) clips.Add(clip);
                else Debug.LogWarning($"[AudioSetupBuilder] Không thấy clip: {path} (Unity đã import chưa?)");
            }
            return new UiSfxEntry { id = id, clips = clips.ToArray(), volume = volume };
        }

        static AudioMixerGroup FindGroup(string name)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(MixerPath))
                if (asset is AudioMixerGroup group && group.name == name) return group;
            return null;
        }

        /// <summary>Tạo mixer bằng API nội bộ của Unity (reflection); lỗi thì bỏ qua và để tay trong Editor.</summary>
        static void EnsureMixer()
        {
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null && FindGroup("UI") != null) return;

            try
            {
                Type controller = typeof(Editor).Assembly.GetType("UnityEditor.Audio.AudioMixerController");
                const BindingFlags all = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                object mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
                if (mixer == null)
                    mixer = controller.GetMethod("CreateMixerControllerAtPath", all).Invoke(null, new object[] { MixerPath });

                object master = controller.GetProperty("masterGroup", all).GetValue(mixer);
                MethodInfo createGroup = controller.GetMethod("CreateNewGroup", all, null, new[] { typeof(string), typeof(bool) }, null);
                MethodInfo addChild = controller.GetMethod("AddChildToParent", all);
                MethodInfo addToView = controller.GetMethod("AddGroupToCurrentView", all);

                foreach (string name in GroupNames)
                {
                    if (FindGroup(name) != null) continue;
                    object group = createGroup.Invoke(mixer, new object[] { name, false });
                    addChild.Invoke(mixer, new[] { group, master });
                    try { addToView?.Invoke(mixer, new[] { group }); } catch (TargetInvocationException) { /* chỉ ảnh hưởng hiển thị trong cửa sổ Mixer */ }
                }

                EditorUtility.SetDirty((UnityEngine.Object)mixer);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(MixerPath, ImportAssetOptions.ForceUpdate);
            }
            catch (Exception exception)
            {
                Exception root = exception is TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
                Debug.LogWarning("[AudioSetupBuilder] Không tự tạo được mixer: " + root + "\n" +
                    $"\nTạo tay: Assets/Create/Audio Mixer → {MixerPath} với group Music, SFX, UI, Ambience rồi chạy lại menu.");
            }
        }
    }
}
#endif
