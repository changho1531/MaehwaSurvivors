using Game.Visuals;
using Game.Weapons;
using UnityEngine;

namespace Game.Enemies.Boss
{
    /// <summary>
    /// 보스 패턴 하나의 데이터: 사용 조건(페이즈 · 거리), 쿨타임, 경고 시간, 데미지.
    /// 패턴 추가 = 데이터 클래스 + 런타임 클래스 + 에셋 1개, BossBehaviour 수정 없음 (무기와 같은 구조).
    /// </summary>
    public abstract class BossPatternData : ScriptableObject
    {
        [Tooltip("이벤트 · 테스트 · 측정 로그에 쓰는 이름")]
        public string displayName = "패턴";
        [Tooltip("이 페이즈부터 사용 (1 = 처음부터, 2 = 2페이즈부터)")]
        [Range(1, 2)] public int minPhase = 1;
        [Tooltip("플레이어와의 거리가 이 범위 안일 때만 후보")]
        [Min(0f)] public float minDistance;
        [Min(0f)] public float maxDistance = 999f;
        [Tooltip("[0] = 1페이즈, [1] = 2페이즈. 패턴이 끝난 뒤부터 센다")]
        public float[] cooldownPerPhase = { 3f, 2.1f };
        [Tooltip("경고 시간 — 방향은 경고가 시작되는 순간 고정")]
        [Min(0f)] public float warningSeconds = 0.6f;
        [Min(0f)] public float damage = 15f;
        [Tooltip("(선택) 실행 순간 재생할 이펙트. 공격 방향으로 돌려 공유 풀에서 꺼낸다 (보스가 사라져도 끝까지 재생)")]
        public BurstEffect effectPrefab;
        [Tooltip("이펙트 높이(발 기준, 칸). 0 = 발밑. 판정·경고 원은 그대로 발 기준 ※")]
        public float effectHeight;

        /// <summary>이펙트를 둘 자리: 보스 발 위치에서 effectHeight만큼 위</summary>
        public Vector2 EffectPosition(BossContext ctx) => ctx.Position + Vector2.up * effectHeight;

        public bool IsAllowed(int phase, float distance) =>
            phase >= minPhase && distance >= minDistance && distance <= maxDistance;

        public float GetCooldown(int phase) => Mathf.Max(0f, LevelTable.Get(cooldownPerPhase, phase));

        /// <summary>보스마다 쿨타임 등 진행 상태를 따로 가지도록</summary>
        public abstract BossPattern CreateRuntime();
    }
}
