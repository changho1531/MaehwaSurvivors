using UnityEngine;

namespace Game.Audio
{
    public enum BgmTrack { None, Normal, Boss }

    // BGM 교차 전환·페이드아웃. AudioSource 2개를 번갈아 쓰고, 실시간으로 진행해 게임 오버(timeScale 0)에도 페이드된다.
    public class BgmPlayer
    {
        readonly AudioSource[] sources = new AudioSource[2];
        readonly float[] from = new float[2];
        readonly float[] to = new float[2];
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
            front = 1 - front;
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

        public void FadeOut(float seconds)
        {
            Current = BgmTrack.None;
            CaptureLevels();
            to[0] = to[1] = 0f;
            BeginFade(seconds);
        }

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
