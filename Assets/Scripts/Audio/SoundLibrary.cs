using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>소리 1종의 데이터. 값은 전부 ※ (설계서 7-L절 기본안) — 코드가 아니라 이 에셋에서 조정한다.</summary>
    [Serializable]
    public class SoundEntry
    {
        public SoundId id;
        public AudioClip clip;
        public SoundCategory category = SoundCategory.Combat;
        [Range(0f, 2f)] public float volume = 1f;
        [Tooltip("재생할 때마다 피치를 ±이 비율만큼 흔든다 (같은 소리가 반복돼도 덜 기계적으로)")]
        [Range(0f, 0.5f)] public float pitchJitter;
        [Tooltip("같은 소리를 다시 내기까지 최소 간격(초). 0이면 제한 없음")]
        [Min(0f)] public float minInterval;
        [Tooltip("이 소리가 동시에 울릴 수 있는 수. 0이면 제한 없음 (전체 상한은 따로)")]
        [Min(0)] public int maxConcurrent;
        [Tooltip("연속으로 날수록 피치가 조금씩 올라간다 (경험치 구슬). 쉬면 원래대로")]
        public bool risingPitch;

        public SoundRule Rule => new(minInterval, maxConcurrent, risingPitch);
    }

    /// <summary>
    /// 소리 ID → 클립 · 볼륨 · 간격 규칙 (설계서 7-L절 구조의 SoundLibrary). 무기 · 적 데이터와 같은 데이터 기반 설계:
    /// 소리를 바꾸거나 간격을 조정해도 코드는 그대로다. 볼륨 설정 화면은 만들지 않으므로(7-C) 볼륨은 여기서만 바꾼다.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Sound Library", fileName = "SoundLibrary")]
    public class SoundLibrary : ScriptableObject
    {
        [Header("전체 ※")]
        [Range(0f, 1f)] public float sfxVolume = 1f;
        [Range(0f, 1f)] public float bgmVolume = 0.5f;
        [Tooltip("전체 효과음 동시 재생 상한 (AudioSource 풀 크기)")]
        [Min(1)] public int maxVoices = 24;

        [Header("연속 피치 상승 (경험치 구슬) ※")]
        [Tooltip("한 번 날 때마다 올라가는 반음 수")]
        [Min(0f)] public float risingStepSemitones = 1f;
        [Tooltip("최대 상승 (12 = 1옥타브)")]
        [Min(0f)] public float risingMaxSemitones = 12f;
        [Tooltip("이만큼 쉬면 원래 피치로")]
        [Min(0f)] public float risingResetSeconds = 0.5f;

        [Header("BGM ※ (비어 있으면 조용히 건너뜀)")]
        public AudioClip normalBgm;
        public AudioClip bossBgm;
        [Min(0f)] public float bgmCrossfadeSeconds = 1f;
        [Min(0f)] public float bgmFadeOutSeconds = 1f;

        [Header("효과음")]
        public List<SoundEntry> entries = new();

        Dictionary<SoundId, SoundEntry> lookup;

        public SoundEntry Find(SoundId id)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<SoundId, SoundEntry>();
                foreach (var entry in entries)
                    if (entry != null && entry.id != SoundId.None)
                        lookup[entry.id] = entry;
            }
            return lookup.TryGetValue(id, out var found) ? found : null;
        }

        public AudioClip GetBgm(BgmTrack track) => track switch
        {
            BgmTrack.Normal => normalBgm,
            BgmTrack.Boss => bossBgm,
            _ => null,
        };

        void OnValidate() => lookup = null; // 인스펙터에서 고치면 다시 만든다
    }
}
