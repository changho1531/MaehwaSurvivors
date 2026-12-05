using System;
using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.Enemies.Boss
{
    // 보스 행동 = 패턴 선택기: 틈(추적) → 후보 고르기 → 패턴(경고 → 실행) 반복.
    // BossPattern만 다루므로 패턴 추가에 이 클래스를 고치지 않는다 (OCP).
    public class BossBehaviour : EnemyBehaviour
    {
        [Tooltip("경고 동작(떨림 · 웅크림 · 붉은 기운 · 회전)에 쓸 그림")]
        [SerializeField] SpriteRenderer artRenderer;

        readonly List<BossPattern> patterns = new();
        readonly List<BossPattern> buffer = new();
        BossEnemyData data;
        BossContext ctx;
        BossPattern current;
        BossPattern last;
        BossPattern opening;
        float gapRemaining;
        float retryRemaining;
        float transitionRemaining;
        bool pendingPhase2;
        bool phase2Triggered; // 전환은 한 판에 한 번
        bool forceOpening;
        bool defeated;

        public event Action<int> PhaseChanged;
        public event Action PhaseTransitionStarted;
        public event Action<string> PatternStarted;
        public event Action<BossPattern> PatternExecuted;
        public event Action<BossPattern> PatternActionEnded;

        public BossEnemyData Data => data;
        public int Phase => ctx?.Phase ?? 1;
        public BossPattern Current => current;
        public BossPattern Last => last;
        public IReadOnlyList<BossPattern> Patterns => patterns;
        public bool IsInGap => current == null && gapRemaining > 0f;
        public bool IsTransitioning => transitionRemaining > 0f;
        public bool IsDefeated => defeated;
        public BossTelegraph Telegraph => ctx?.Telegraph;
        // 테스트·시연용 고정 난수 (0~1). 음수면 무작위
        public float FixedRoll { get; set; } = -1f;

        BossPattern requested;

        // 개발자 모드: 쿨타임·페이즈·거리 무시하고 다음 패턴 지정
        public void RequestPattern(BossPattern pattern)
        {
            requested = pattern;
            gapRemaining = 0f;
            retryRemaining = 0f;
        }

        protected override void Awake()
        {
            base.Awake();
            data = Owner.Data as BossEnemyData;
            ctx = new BossContext
            {
                Owner = Owner,
                Body = Body,
                Telegraph = BossTelegraph.Create(transform),
                Art = new BossArt(artRenderer),
            };
            ctx.Executed += p => PatternExecuted?.Invoke(p);
            ctx.ActionEnded += p => PatternActionEnded?.Invoke(p);
            if (data == null)
                return;
            foreach (var patternData in data.patterns)
            {
                if (patternData == null)
                    continue;
                var pattern = patternData.CreateRuntime();
                patterns.Add(pattern);
                if (patternData == data.phase2OpeningPattern)
                    opening = pattern;
            }
        }

        public override void ResetState()
        {
            if (current != null)
                current.Cancel(ctx);
            current = null;
            last = null;
            ctx.Phase = 1;
            gapRemaining = 0f;
            retryRemaining = 0f;
            transitionRemaining = 0f;
            pendingPhase2 = false;
            phase2Triggered = false;
            forceOpening = false;
            requested = null;
            defeated = false;
            foreach (var pattern in patterns)
                pattern.ResetCooldown();
            ctx.Art.ResetPose();
            ctx.Telegraph.Hide();
        }

        public void OnDefeated()
        {
            defeated = true;
            if (current != null)
                current.Cancel(ctx);
            current = null;
            transitionRemaining = 0f;
            ctx.Stop();
        }

        public override void Tick(Transform target, float dt)
        {
            if (data == null || defeated)
            {
                Body.linearVelocity = Vector2.zero;
                return;
            }
            if (ctx.Player != target)
            {
                ctx.Player = target;
                ctx.PlayerHealth = target.GetComponent<PlayerHealth>();
                ctx.PlayerCollider = target.GetComponent<Collider2D>();
                ctx.BodyCollider = GetComponent<Collider2D>();
            }

            // 쿨타임은 패턴이 끝난 뒤부터 센다
            foreach (var pattern in patterns)
                if (pattern != current)
                    pattern.TickCooldown(dt);

            if (!phase2Triggered && Owner.CurrentHp <= data.maxHp * data.phase2HpRatio)
            {
                phase2Triggered = true;
                pendingPhase2 = true;
            } // 진행 중인 패턴은 끝까지 마친 뒤 전환

            if (transitionRemaining > 0f)
            {
                ctx.Stop();
                transitionRemaining -= dt;
                ctx.Art.Glow(0.5f + 0.5f * Mathf.Abs(Mathf.Sin(transitionRemaining * 12f)));
                if (transitionRemaining <= 0f)
                    EnterPhase2();
                return;
            }

            if (current != null)
            {
                if (!current.Tick(ctx, dt))
                    return;
                current.StartCooldown(ctx.Phase);
                last = current;
                current = null;
                gapRemaining = data.GetGap(ctx.Phase);
            }

            if (pendingPhase2)
            {
                StartTransition();
                return;
            }

            ctx.Chase();
            if (gapRemaining > 0f)
            {
                gapRemaining -= dt;
                return;
            }

            retryRemaining -= dt;
            if (retryRemaining > 0f)
                return;
            retryRemaining = data.retrySeconds;

            // 화면 밖(걸어 들어오는 중)에서는 패턴 없음
            if (!ScreenCheck.IsVisible(Body.position))
                return;

            // 우선순위: 디버그 요청 → 2페이즈 첫 패턴 → 거리·페이즈 기준 무작위
            BossPattern next;
            if (requested != null)
                next = requested;
            else if (forceOpening && opening != null)
                next = opening; // 페이즈가 바뀐 걸 바로 보여 준다
            else
            {
                float roll = FixedRoll >= 0f ? FixedRoll : UnityEngine.Random.value;
                next = BossPatternSelector.Choose(patterns, ctx.Phase, ctx.Distance, last, roll, buffer);
            }
            if (next == null)
                return;
            if (next == requested)
                requested = null;
            else
                forceOpening = false;
            StartPattern(next);
        }

        void StartPattern(BossPattern pattern)
        {
            current = pattern;
            pattern.Begin(ctx);
            PatternStarted?.Invoke(pattern.Name);
        }

        void StartTransition()
        {
            pendingPhase2 = false;
            transitionRemaining = Mathf.Max(0.0001f, data.phaseTransitionSeconds);
            ctx.Stop();
            PhaseTransitionStarted?.Invoke();
        }

        void EnterPhase2()
        {
            ctx.Phase = 2;
            ctx.Art.ResetPose();
            foreach (var pattern in patterns)
                pattern.ResetCooldown();
            gapRemaining = 0f;
            retryRemaining = 0f;
            forceOpening = true;
            PhaseChanged?.Invoke(2);
        }
    }
}
