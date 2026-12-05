using System.Collections;
using Game.Core;
using Game.Enemies;
using Game.Enemies.Boss;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>인게임 BGM 흐름: 플레이 시작 → 일반곡, 보스 등장 → 보스곡, 게임 끝 → 페이드아웃 뒤 결과 소리.</summary>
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

        // Start: 씬 이동 정리가 끝난 뒤라 재시작한 판에서도 일반곡부터
        void Start() => Music?.Play(BgmTrack.Normal, 0f);

        static void OnBossSpawned(Enemy boss) => Music?.Play(BgmTrack.Boss, Crossfade);

        void OnStateChanged(GameState previous, GameState next)
        {
            if (next is not (GameState.GameOver or GameState.GameClear))
                return;
            // 보스 처치와 사망이 같은 프레임이면 GameOver → GameClear로 한 번 더 온다
            StopAllCoroutines();
            Music?.FadeOut(FadeOutSeconds);
            StartCoroutine(PlayResultAfterFade(next == GameState.GameClear ? SoundId.Result_Clear : SoundId.Result_GameOver));
        }

        IEnumerator PlayResultAfterFade(SoundId result)
        {
            IsWaitingForResult = true;
            yield return new WaitForSecondsRealtime(FadeOutSeconds); // 결과 화면 중엔 게임 시간이 0
            IsWaitingForResult = false;
            Play(result);
        }
    }
}
