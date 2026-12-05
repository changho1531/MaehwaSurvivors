using System;
using System.Collections;
using Game.Core;
using Game.Player;
using Game.Pooling;
using Game.Progression;
using UnityEngine;

namespace Game.Enemies.Boss
{
    /// <summary>
    /// 보스 등장 · 처치. 보스 단계 이벤트에 화면 밖 위쪽에 보스를 만들고, 처치되면 슬로 모션 → 화면 정리 → GameClear.
    /// 한 판 1마리라 풀을 쓰지 않는다.
    /// </summary>
    public class BossSpawner : MonoBehaviour
    {
        [SerializeField] WaveDirector waves;
        [SerializeField] EnemySpawner spawner;
        [SerializeField] Enemy bossPrefab;
        [SerializeField] Transform player;
        [SerializeField] RunStats stats;
        [SerializeField] XpDropper xpDropper;
        [Tooltip("이 카메라 시야 바로 위쪽 바깥에서 생성")]
        [SerializeField] Camera viewCamera;
        [Header("※ 예시값")]
        [SerializeField, Min(0f)] float spawnMargin = 1.5f;
        [Tooltip("처치 연출: 게임 속도 배율과 실시간 길이")]
        [SerializeField, Range(0.05f, 1f)] float defeatTimeScale = 0.3f;
        [SerializeField, Min(0f)] float defeatSeconds = 0.5f;

        PlayerHealth playerHealth;
        float damageDealt;
        float fightStartedAt;
        float fightSeconds;

        /// <summary>(보스) — HP 바, 등장 문구, (이후) AI 대사 ELITE_SEEN</summary>
        public event Action<Enemy> BossSpawned;
        /// <summary>HP 0이 된 순간 (클리어 화면은 연출 뒤)</summary>
        public event Action BossDefeated;

        public Enemy Boss { get; private set; }
        public BossBehaviour Behaviour { get; private set; }
        public bool IsDefeated { get; private set; }
        public float DamageDealt => damageDealt;

        void Awake()
        {
            if (player != null)
                playerHealth = player.GetComponent<PlayerHealth>();
        }

        void OnEnable()
        {
            if (waves != null)
                waves.BossPhaseStarted += OnBossPhaseStarted;
        }

        void OnDisable()
        {
            if (waves != null)
                waves.BossPhaseStarted -= OnBossPhaseStarted;
        }

        void OnBossPhaseStarted(bool early, float at) => SpawnBoss();

        /// <summary>보스 생성. 이미 있으면 그대로 (BossPhaseStarted 한 번에 1마리).</summary>
        public Enemy SpawnBoss()
        {
            if (Boss != null || bossPrefab == null || player == null)
                return Boss;

            // 화면 밖 위쪽에서 걸어 들어온다
            float up = viewCamera != null && viewCamera.orthographic ? viewCamera.orthographicSize : 6f;
            var position = player.position + Vector3.up * (up + spawnMargin);
            Boss = Instantiate(bossPrefab, position, Quaternion.identity);
            Boss.name = bossPrefab.name;
            Behaviour = Boss.GetComponent<BossBehaviour>();
            Boss.SetSource(spawner);
            // 보스 속도는 웨이브 배율·상한 없이 데이터 값 그대로
            Boss.Init(player, OnBossDown, Boss.Data.moveSpeed);
            Boss.Damaged += OnBossDamaged;
            damageDealt = 0f;
            fightStartedAt = stats != null ? stats.Elapsed : Time.time;
            BossSpawned?.Invoke(Boss);
            return Boss;
        }

        void OnBossDamaged(float amount) => damageDealt += amount;

        // 풀 반환 대신: 연출이 끝날 때까지 화면에 남긴다
        void OnBossDown(Enemy boss)
        {
            if (IsDefeated)
                return;
            IsDefeated = true;
            fightSeconds = (stats != null ? stats.Elapsed : Time.time) - fightStartedAt;
            if (playerHealth != null)
                playerHealth.DamageLocked = true;
            if (Behaviour != null)
                Behaviour.OnDefeated();
            BossDefeated?.Invoke();

            // 같은 프레임에 플레이어가 먼저 죽었으면 클리어 우선
            if (GameManager.IsIn(GameState.GameOver) && playerHealth != null && playerHealth.DiedFrame == Time.frameCount)
            {
                FinishClear();
                return;
            }
            StartCoroutine(DefeatSequence());
        }

        IEnumerator DefeatSequence()
        {
            var art = Boss.GetComponentInChildren<SpriteRenderer>();
            var baseColor = art != null ? art.color : Color.white;
            Time.timeScale = defeatTimeScale;
            float t = 0f;
            while (t < defeatSeconds)
            {
                t += Time.unscaledDeltaTime;
                if (art != null)
                {
                    float k = Mathf.Clamp01(t / Mathf.Max(0.01f, defeatSeconds));
                    var c = Color.Lerp(baseColor, new Color(1f, 0.15f, 0.1f), Mathf.Abs(Mathf.Sin(t * 30f)));
                    c.a = 1f - k;
                    art.color = c;
                }
                yield return null;
            }
            while (!GameManager.IsIn(GameState.Play) && GameManager.Current != null && !GameManager.IsIn(GameState.GameOver))
                yield return null;
            if (GameManager.IsIn(GameState.GameOver))
                yield break; // 끝난 판은 클리어로 바꾸지 않는다 (같은 프레임만 예외)
            if (GameManager.IsIn(GameState.Play))
                Time.timeScale = 1f;
            FinishClear();
        }

        void FinishClear()
        {
            Boss.gameObject.SetActive(false);
            // 곧바로 클리어라 남은 적·투사체·구슬을 모두 정리
            if (spawner != null)
            {
                spawner.ReleaseAll();
                spawner.enabled = false;
            }
            PrefabPools.ReleaseAll();
            if (xpDropper != null)
                xpDropper.StopDropsAndClear();
            if (stats != null && waves != null)
                stats.RecordClear(waves.BossSummonedEarly, waves.BossPhaseStartedAt);
            GameManager.TryChangeState(GameState.GameClear);
        }

        /// <summary>개발용 측정: 보스에게 준 초당 데미지·처치 시간 → HP 확정용</summary>
        public string MeasurementLine
        {
            get
            {
                if (Boss == null)
                    return null;
                float seconds;
                if (IsDefeated)
                    seconds = fightSeconds;
                else
                {
                    float now = stats != null ? stats.Elapsed : Time.time;
                    seconds = now - fightStartedAt;
                }

                float dps = seconds > 0f ? damageDealt / seconds : 0f;
                string result = IsDefeated ? "처치" : "미처치";
                return $"[보스 측정] {result}  전투 {seconds:0.0}초  준 데미지 {damageDealt:0}  초당 {dps:0.0}  (최대 HP {Boss.Data.maxHp:0})";
            }
        }
    }
}
