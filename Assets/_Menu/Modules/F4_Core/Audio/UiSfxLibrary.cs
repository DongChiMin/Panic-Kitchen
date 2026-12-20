using System;
using PanicKitchen.Feel;
using UnityEngine;
using UnityEngine.Audio;

namespace PanicKitchen.Menu.Core
{
    [Serializable]
    public sealed class UiSfxEntry
    {
        public UiSfx id;
        [Tooltip("Nhiều clip = random một clip mỗi lần phát. Rỗng = không âm thanh.")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 0.8f;
        public Vector2 pitchRange = new Vector2(0.98f, 1.02f);
        [Tooltip("Phát chồng clip N lần cùng lúc để to hơn (≈ +6dB mỗi lần gấp đôi) — dùng cho clip gốc quá nhỏ.")]
        [Range(1, 3)] public int layers = 1;
    }

    [Serializable]
    public sealed class MusicEntry
    {
        public MusicCue id;
        [Tooltip("Nhiều clip = random một clip mỗi lần vào ngữ cảnh. Rỗng = im lặng.")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 0.6f;
        public bool loop = true;
        [Tooltip("Có clip: phát clips trước (một lần) rồi chuyển sang clip này và lặp.")]
        public AudioClip loopClip;
    }

    /// <summary>Map UiSfx → clip. Dựng bằng menu PanicKitchen/Audio/Build UI Sfx Library; nạp từ Resources/UiSfxLibrary.</summary>
    [CreateAssetMenu(fileName = "UiSfxLibrary", menuName = "PanicKitchen/UI Sfx Library")]
    public sealed class UiSfxLibrary : ScriptableObject
    {
        public UiSfxEntry[] entries = Array.Empty<UiSfxEntry>();
        public MusicEntry[] music = Array.Empty<MusicEntry>();

        public MusicEntry GetMusic(MusicCue id)
        {
            foreach (MusicEntry entry in music)
                if (entry.id == id) return entry;
            return null;
        }

        [Header("Mixer group")]
        public AudioMixerGroup uiGroup;
        public AudioMixerGroup sfxGroup;
        public AudioMixerGroup musicGroup;

        public UiSfxEntry Get(UiSfx id)
        {
            foreach (UiSfxEntry entry in entries)
                if (entry.id == id) return entry;
            return null;
        }
    }
}
