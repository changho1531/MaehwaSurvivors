using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// 실제로 소리를 내는 쪽.
    /// 테스트가 가짜로 바꿔 어떤 소리가 요청됐는지 확인한다
    /// </summary>
    public interface ISoundOutput
    {
        /// <summary>재생하고 정지용 번호를 돌려준다. 빈 음성이 없으면 -1.</summary>
        int Play(SoundId id, AudioClip clip, SoundCategory category, float volume, float pitch, bool loop);
        void Stop(int handle);
        /// <summary>
        /// 전투 · 결과 소리를 멈춘다.
        /// keepUi: 씬 이동 중 버튼 소리는 끝까지 둔다
        /// </summary>
        void StopAll(bool keepUi);
    }

    /// <summary>AudioSource 풀. 짧은 효과음이 초당 수십 번이라 미리 만든 음성을 돌려 쓰고, 빈 음성이 없으면 생략한다.</summary>
    public class AudioSourceOutput : ISoundOutput
    {
        readonly AudioSource[] voices;
        readonly SoundCategory[] categories;
        // 음성 칸마다 "몇 번째로 재사용됐나" 세대 번호. 정지 번호(handle)에 함께 담아,
        // 칸이 다른 소리로 재사용된 뒤 예전 번호로 Stop을 불러도 새 소리를 끄지 않게 한다.
        readonly int[] generations;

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
                // handle 만들기: 세대 번호를 1 올리고(& 0xFFFF = 0~65535에서 한 바퀴 돌게),
                // 아래 8비트에 칸 번호(i), 그 위에 세대 번호를 붙여 int 하나로 만든다.
                // 예) 칸 3, 세대 5 → (5 << 8) | 3 = 5×256 + 3 = 1283
                generations[i] = (generations[i] + 1) & 0xFFFF;
                return (generations[i] << 8) | i;
            }
            return -1;
        }

        public void Stop(int handle)
        {
            if (handle < 0)
                return;
            // handle 풀기: 아래 8비트(& 0xFF) = 칸 번호, 나머지(>> 8) = 세대 번호.
            // 세대가 지금과 다르면 그 칸은 이미 다른 소리가 쓰고 있으므로 멈추지 않는다.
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
