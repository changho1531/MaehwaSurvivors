using Game.Visuals;
using UnityEngine;

namespace Game.Enemies.Boss
{
    /// <summary>
    /// 보스 패턴 혈풍선 (2페이즈): 회전하며 플레이어 쪽으로 밀고 들어온다. 주변 원 안은 계속 데미지, 끝나면 어지러움(반격 기회).
    /// 회전은 소용돌이 이펙트로만 보여 준다 — 보스 그림까지 돌리면 캐릭터가 뒤집혀 보여서.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Boss Pattern/Whirlwind", fileName = "BossPattern_Whirlwind")]
    public class WhirlwindPatternData : BossPatternData
    {
        [Min(0.1f)] public float spinSeconds = 2f;
        [Min(0f)] public float moveSpeed = 3f;
        [Min(0.1f)] public float radius = 1.5f;
        [Tooltip("끝나고 멈춰 있는 시간")]
        [Min(0f)] public float dizzySeconds = 1f;

        void Reset()
        {
            displayName = "혈풍선";
            minPhase = 2;
            cooldownPerPhase = new[] { 10f };
            warningSeconds = 0.8f;
            damage = 20f; // 초당
            effectHeight = 0.8f; // 발밑에 깔리면 무슨 이펙트인지 안 보여서 손 높이에서 돈다
        }

        public override BossPattern CreateRuntime() => new WhirlwindPattern(this);
    }

    /// <summary>혈풍선 패턴의 실행부: 회전하며 추적하고 원 안에 초당 데미지를 준다.</summary>
    public class WhirlwindPattern : BossPattern<WhirlwindPatternData>
    {
        float elapsed;
        BurstEffect vortex;

        public WhirlwindPattern(WhirlwindPatternData data) : base(data) { }

        public bool IsSpinning => !InWarning && elapsed < Data.spinSeconds;
        public bool IsDizzy => !InWarning && elapsed >= Data.spinSeconds;

        protected override void OnWarningStart(BossContext ctx)
        {
            elapsed = 0f;
            // 이펙트 길이를 데이터에서 받아 회전이 끝나는 순간 사라지게
            vortex = ctx.PlayEffect(Data.effectPrefab, Data.EffectPosition(ctx), Vector2.right, Data.radius, Data.warningSeconds + Data.spinSeconds);
        }

        protected override void OnWarningTick(BossContext ctx, float progress)
        {
            ctx.Art.Crouch(progress);
            ctx.Art.Glow(progress);
        }

        void FollowVortex(BossContext ctx)
        {
            if (vortex != null && vortex.isActiveAndEnabled)
                vortex.transform.position = Data.EffectPosition(ctx); // 풀 오브젝트라 자식으로 두지 않고 따라가게만
        }

        protected override void OnExecuteStart(BossContext ctx)
        {
            elapsed = 0f;
            ctx.Telegraph.ShowDisk(Data.radius);
        }

        protected override bool OnExecuteTick(BossContext ctx, float dt)
        {
            elapsed += dt;
            if (elapsed < Data.spinSeconds)
            {
                ctx.Body.linearVelocity = ctx.DirectionToPlayer * Data.moveSpeed;
                FollowVortex(ctx);
                ctx.Art.Glow(1f);
                if (ctx.Player != null && ctx.Distance <= Data.radius)
                    ctx.HitPlayer(Data.damage * dt);
                return false;
            }

            EndAction(ctx);
            ctx.Stop();
            ctx.Telegraph.Hide();
            ctx.Art.ResetPose();
            return elapsed >= Data.spinSeconds + Data.dizzySeconds;
        }
    }
}
