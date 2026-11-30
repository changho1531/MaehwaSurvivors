using UnityEngine;

namespace Game.Audio
{
    public enum BgmTrack { None, Normal, Boss }

    /// <summary>
    /// BGM 2곡(일반 · 보스) 반복 재생과 교차 전환 · 페이드아웃 (설계서 7-L BGM 규칙).
    /// AudioSource 2개를 번갈아 쓴다: 새 곡은 0에서 올리고 이전 곡은 지금 볼륨에서 0으로 내린다.
    /// 실시간으로 진행해 게임 오버(게임 시간 0)에도 페이드된다.
    /// 클립이 비어 있어도 "지금 어느 곡 차례인지"는 바뀌므로, BGM 파일을 넣기 전에도 흐름을 테스트할 수 있다.
    /// </summary>
    public class BgmPlayer
    {
        readonly AudioSource[] sources = new AudioSource[2];
        readonly float[] from = new float[2];   // 페이드 시작 볼륨 (0~1 배율)
        readonly float[] to = new float[2];     // 페이드 목표 볼륨
        readonly SoundLibrary library;
        int front;
        float fadeSeconds;
        float fadeProgress = 1f;

        public BgmTrack Current { get; private set; } = BgmTrack.None;

        public BgmPlayer(Transform parent, SoundLibrary library)
        {
            this.library = library;
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject($"BGM {i}");
                go.transform.SetParent(parent, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                source.volume = 0f;
                sources[i] = source;
            }
        }

        float Volume => library != null ? library.bgmVolume : 0.5f;

        /// <summary>곡 전환 (seconds 동안 교차). 같은 곡이 이미 나오고 있으면 그대로.</summary>
        public void Play(BgmTrack track, float seconds)
        {
            if (track == Current)
                return;
            if (track == BgmTrack.None)
            {
                FadeOut(seconds);
                return;
            }

            Current = track;
            CaptureLevels();
            front = 1 - front; // 이전 곡은 뒤로 보내 내리고, 비어 있던 쪽에서 새 곡을 올린다
            var source = sources[front];
            source.Stop();
            source.clip = library != null ? library.GetBgm(track) : null;
            source.volume = 0f;
            if (source.clip != null)
                source.Play();
            from[front] = 0f;
            to[front] = 1f;
            to[1 - front] = 0f;
            BeginFade(seconds);
        }

        /// <summary>지금 곡을 seconds 동안 줄여 끈다 (클리어 · 게임 오버).</summary>
        public void FadeOut(float seconds)
        {
            Current = BgmTrack.None;
            CaptureLevels();
            to[0] = to[1] = 0f;
            BeginFade(seconds);
        }

        /// <summary>즉시 정지 (씬 이동).</summary>
        public void Stop()
        {
            foreach (var source in sources)
            {
                source.Stop();
                source.volume = 0f;
            }
            Current = BgmTrack.None;
            fadeProgress = 1f;
        }

        void CaptureLevels()
        {
            for (int i = 0; i < 2; i++)
                from[i] = Volume > 0f ? sources[i].volume / Volume : 0f;
        }

        void BeginFade(float seconds)
        {
            fadeSeconds = seconds;
            fadeProgress = 0f;
            Tick(0f);
        }

        /// <summary>AudioManager가 매 프레임 실시간 간격으로 부른다.</summary>
        public void Tick(float unscaledDt)
        {
            if (fadeProgress >= 1f)
                return;
            fadeProgress = fadeSeconds > 0f ? Mathf.Min(1f, fadeProgress + unscaledDt / fadeSeconds) : 1f;
            for (int i = 0; i < 2; i++)
            {
                sources[i].volume = Volume * Mathf.Lerp(from[i], to[i], fadeProgress);
                if (fadeProgress >= 1f && to[i] <= 0f)
                    sources[i].Stop();
            }
        }
    }
}
