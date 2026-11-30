using System.Collections;
using Game.Core;
using Game.Enemies;
using Game.Enemies.Boss;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// 인게임 BGM 흐름 (7-L BGM 규칙): 플레이 시작 → 일반곡 / 보스 등장 → 보스곡으로 교차 전환 /
    /// 클리어 · 게임 오버 → 페이드아웃이 끝난 뒤 결과 소리. 타이틀에는 BGM이 없다 (씬 이동 때 AudioManager가 끈다).
    /// </summary>
    public class MusicDirector : SoundBinder
    {
        [SerializeField] BossSpawner bossSpawner;

        /// <summary>결과 소리를 기다리는 중 (테스트용)</summary>
        public bool IsWaitingForResult { get; private set; }

        static BgmPlayer Music => AudioManager.Current != null ? AudioManager.Current.Music : null;
        static float Crossfade => AudioManager.Current != null ? AudioManager.Current.Library.bgmCrossfadeSeconds : 1f;
        static float FadeOutSeconds => AudioManager.Current != null ? AudioManager.Current.Library.bgmFadeOutSeconds : 1f;

        void OnEnable()
        {
            if (Fsm != null)
                Fsm.StateChanged += OnStateChanged;
            if (bossSpawner != null)
                bossSpawner.BossSpawned += OnBossSpawned;
        }

        void OnDisable()
        {
            if (Fsm != null)
                Fsm.StateChanged -= OnStateChanged;
            if (bossSpawner != null)
                bossSpawner.BossSpawned -= OnBossSpawned;
        }

        // Start: 씬 이동 정리(AudioManager.OnSceneChanged)가 끝난 뒤라 다시 시작한 판에서도 일반곡부터
        void Start() => Music?.Play(BgmTrack.Normal, 0f);

        static void OnBossSpawned(Enemy boss) => Music?.Play(BgmTrack.Boss, Crossfade);

        void OnStateChanged(GameState previous, GameState next)
        {
            if (next is not (GameState.GameOver or GameState.GameClear))
                return;
            // 보스 처치와 사망이 같은 프레임이면 GameOver → GameClear로 한 번 더 온다 → 마지막 결과로 다시 기다린다
            StopAllCoroutines();
            Music?.FadeOut(FadeOutSeconds);
            StartCoroutine(PlayResultAfterFade(next == GameState.GameClear ? SoundId.Result_Clear : SoundId.Result_GameOver));
        }

        IEnumerator PlayResultAfterFade(SoundId result)
        {
            IsWaitingForResult = true;
            yield return new WaitForSecondsRealtime(FadeOutSeconds); // 결과 화면 중에는 게임 시간이 0
            IsWaitingForResult = false;
            Play(result);
        }
    }
}
