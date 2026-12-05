using Game.CameraSystem;
using Game.Pooling;
using Game.Visuals;
using UnityEngine;

namespace Game.Enemies.Boss
{
    /// <summary>보스 카메라·폭발 연출만. 보스 이벤트를 구독만 하므로 보스 로직은 이 클래스를 모른다. 처치 연출은 슬로 모션 중이라 실시간 기준.</summary>
    public class BossPresentation : MonoBehaviour
    {
        [SerializeField] BossSpawner spawner;
        [SerializeField] CameraFx cameraFx;
        [Header("※ 예시값")]
        [SerializeField] float appearShake = 0.3f;
        [SerializeField, Min(0f)] float appearShakeSeconds = 0.7f;
        [SerializeField] float phaseShake = 0.4f;
        [SerializeField, Min(0f)] float phaseShakeSeconds = 0.6f;
        [Tooltip("페이즈 전환 때 화면 크기 배율 (1보다 작으면 당겨짐)")]
        [SerializeField, Range(0.5f, 1f)] float phaseZoom = 0.9f;
        [Tooltip("처치 순간 보스 쪽으로 옮길 초점 비율 (0 = 플레이어, 1 = 보스)")]
        [SerializeField, Range(0f, 1f)] float defeatFocus = 0.6f;
        [SerializeField, Range(0.4f, 1f)] float defeatZoom = 0.7f;
        [SerializeField, Min(0.05f)] float defeatSeconds = 0.45f;
        [Header("폭발 이펙트 (비우면 없음)")]
        [Tooltip("2페이즈 전환: 붉은 기운이 터짐")]
        [SerializeField] BurstEffect phaseBurst;
        [Tooltip("처치: 슬로 모션 동안 터짐 — 프리팹 길이는 게임 시간 기준이라 슬로 배율을 곱한 값")]
        [SerializeField] BurstEffect defeatBurst;
        [SerializeField, Min(0.1f)] float burstRadius = 3f;
        [Tooltip("보스 발밑(피벗)에서 몸 중심까지 높이")]
        [SerializeField] float burstHeight = 1f;

        BossBehaviour behaviour;
        Enemy boss;

        void OnEnable()
        {
            if (spawner == null)
                return;
            spawner.BossSpawned += OnBossSpawned;
            spawner.BossDefeated += OnBossDefeated;
        }

        void OnDisable()
        {
            if (spawner != null)
            {
                spawner.BossSpawned -= OnBossSpawned;
                spawner.BossDefeated -= OnBossDefeated;
            }
            if (behaviour != null)
                behaviour.PhaseTransitionStarted -= OnPhaseTransition;
            behaviour = null;
        }

        void OnBossSpawned(Enemy spawned)
        {
            boss = spawned;
            behaviour = spawned.GetComponent<BossBehaviour>();
            if (behaviour != null)
                behaviour.PhaseTransitionStarted += OnPhaseTransition;
            if (cameraFx != null)
                cameraFx.Shake(appearShake, appearShakeSeconds);
        }

        void OnPhaseTransition()
        {
            PlayBurst(phaseBurst);
            if (cameraFx == null)
                return;
            cameraFx.Shake(phaseShake, phaseShakeSeconds);
            cameraFx.ZoomPulse(phaseZoom, phaseShakeSeconds * 0.4f, phaseShakeSeconds * 0.8f);
        }

        void OnBossDefeated()
        {
            PlayBurst(defeatBurst);
            if (cameraFx == null || boss == null)
                return;
            // 카메라가 플레이어 기준이라 보스까지 거리 × 비율만큼 초점을 옮긴다
            Vector2 toBoss = boss.transform.position - cameraFx.transform.position + (Vector3)cameraFx.Offset;
            cameraFx.FocusAndZoom(toBoss * defeatFocus, defeatZoom, defeatSeconds);
            cameraFx.Shake(appearShake, defeatSeconds, unscaled: true);
        }

        void PlayBurst(BurstEffect prefab)
        {
            if (prefab == null || boss == null)
                return;
            var pool = PrefabPools.For(prefab, 1);
            var at = (Vector2)boss.transform.position + Vector2.up * burstHeight;
            pool.Get(at).Play(at, burstRadius, pool.Release);
        }
    }
}
