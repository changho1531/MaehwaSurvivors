using UnityEngine;

namespace Game.Audio
{
    // 테스트가 가짜로 바꿔 어떤 소리가 요청됐는지 확인한다
    public interface ISoundOutput
    {
        int Play(SoundId id, AudioClip clip, SoundCategory category, float volume, float pitch, bool loop);
        void Stop(int handle);
        // keepUi: 씬 이동 중 버튼 소리는 끝까지 둔다
        void StopAll(bool keepUi);
    }

    // AudioSource 풀. 짧은 효과음이 초당 수십 번이라 미리 만든 음성을 돌려 쓰고, 빈 음성이 없으면 생략한다.
    public class AudioSourceOutput : ISoundOutput
    {
        readonly AudioSource[] voices;
        readonly SoundCategory[] categories;
        readonly int[] generations; // 재사용된 음성을 예전 번호로 멈추지 않게

        public AudioSourceOutput(Transform parent, int count)
        {
            count = Mathf.Max(1, count);
            voices = new AudioSource[count];
            categories = new SoundCategory[count];
            generations = new int[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"Voice {i}");
                go.transform.SetParent(parent, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                voices[i] = source;
            }
        }

        public int Play(SoundId id, AudioClip clip, SoundCategory category, float volume, float pitch, bool loop)
        {
            for (int i = 0; i < voices.Length; i++)
            {
                var source = voices[i];
                if (source.isPlaying)
                    continue;
                source.clip = clip;
                source.volume = volume;
                source.pitch = pitch;
                source.loop = loop;
                // 일시정지는 AudioListener.pause로 한 번에 건다. UI 소리만 예외
                source.ignoreListenerPause = category == SoundCategory.UI;
                source.Play();
                categories[i] = category;
                generations[i] = (generations[i] + 1) & 0xFFFF;
                return (generations[i] << 8) | i;
            }
            return -1;
        }

        public void Stop(int handle)
        {
            if (handle < 0)
                return;
            int index = handle & 0xFF;
            if (index < voices.Length && generations[index] == handle >> 8)
                voices[index].Stop();
        }

        public void StopAll(bool keepUi)
        {
            for (int i = 0; i < voices.Length; i++)
                if (!keepUi || categories[i] != SoundCategory.UI)
                    voices[i].Stop();
        }
    }
}
