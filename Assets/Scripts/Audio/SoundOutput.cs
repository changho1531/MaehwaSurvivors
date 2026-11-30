using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// 실제로 소리를 내는 쪽. AudioManager는 "낼지 말지"까지만 판단하고 여기 넘긴다 →
    /// 테스트는 이것을 가짜로 바꿔 "어떤 소리가 요청됐나"를 확인한다 (DialogueClient 교체와 같은 방식).
    /// </summary>
    public interface ISoundOutput
    {
        /// <summary>재생하고 정지용 번호를 돌려준다. 빈 음성이 없으면 -1.</summary>
        int Play(SoundId id, AudioClip clip, SoundCategory category, float volume, float pitch, bool loop);
        void Stop(int handle);
        /// <summary>전투 · 결과 소리를 멈춘다. keepUi면 UI 소리는 끝까지 둔다 (씬 이동 중 버튼 소리).</summary>
        void StopAll(bool keepUi);
    }

    /// <summary>
    /// AudioSource 풀 (전체 동시 재생 상한 = 음성 수). 효과음은 1초도 안 되는 짧은 소리가 초당 수십 번이라
    /// 재생마다 오브젝트를 만들지 않고 미리 만든 음성을 돌려 쓴다 (오브젝트 풀링 원칙). 비어 있는 음성이 없으면 그 소리는 생략.
    /// 모든 효과음은 2D (화면 중앙 고정 시점이라 거리 감쇠가 의미 없음).
    /// </summary>
    public class AudioSourceOutput : ISoundOutput
    {
        readonly AudioSource[] voices;
        readonly SoundCategory[] categories;
        readonly int[] generations; // 음성이 재사용된 뒤 예전 번호로 멈추지 않게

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
                // 일시정지는 AudioListener.pause로 한 번에 건다. UI 소리만 그 영향을 받지 않게 한다 (7-L 규칙)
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
