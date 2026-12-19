using System;
using System.Collections.Generic;
using UnityEngine;

namespace PanicKitchen.Feel
{
    [Serializable]
    public class FeelCue
    {
        public string name;
        public FeelEvent trigger;

        [Header("Lặp (tuỳ chọn)")]
        [Tooltip("Có dừng lặp khi xảy ra sự kiện stopTrigger (cùng sourceId) không.")]
        public bool repeatUntilStop;
        public FeelEvent stopTrigger;
        [Min(0.05f)] public float repeatInterval = 0.5f;
        [Tooltip("Giới hạn an toàn: tự dừng sau chừng này giây nếu không nhận được stopTrigger.")]
        public float maxLoopSeconds = 20f;

        [Header("Âm thanh")]
        public AudioClip[] clips;
        [Tooltip("Chọn clip theo sourceId (vd: sao thứ 1/2/3 → clip 1/2/3) thay vì ngẫu nhiên.")]
        public bool clipBySourceId;
        [Range(0f, 1f)] public float volume = 1f;
        public Vector2 pitchRange = new Vector2(0.96f, 1.04f);
        [Tooltip("true = âm 3D theo vị trí trạm; false = 2D (UI, nhịp màn chơi).")]
        public bool spatial;

        [Header("VFX")]
        public GameObject vfxPrefab;
        public Vector3 vfxOffset = new Vector3(0f, 1f, 0f);
        public float vfxLifetime = 2f;
    }

    [CreateAssetMenu(fileName = "GameFeelConfig", menuName = "PanicKitchen/Game Feel Config")]
    public class GameFeelConfigSO : ScriptableObject
    {
        public List<FeelCue> cues = new List<FeelCue>();

        [Header("Bước chân / bụi")]
        public AudioClip[] footsteps;
        [Range(0f, 1f)] public float footstepVolume = 0.35f;
        public float footstepInterval = 0.34f;
        public GameObject runPuffPrefab;
        public float runPuffInterval = 0.3f;
        [Tooltip("Tốc độ (đơn vị/giây) tối thiểu để tính là đang chạy.")]
        public float minRunSpeed = 0.8f;

        [Header("Âm 3D (trạm bếp)")]
        public float spatialMinDistance = 12f;
        public float spatialMaxDistance = 45f;

        [Header("Âm cảnh (lặp suốt màn Gameplay)")]
        public AudioClip[] ambienceClips;
        [Range(0f, 1f)] public float ambienceVolume = 0.12f;

        [Header("Mixer group (tuỳ chọn)")]
        public UnityEngine.Audio.AudioMixerGroup sfxGroup;
        public UnityEngine.Audio.AudioMixerGroup ambienceGroup;
    }
}
