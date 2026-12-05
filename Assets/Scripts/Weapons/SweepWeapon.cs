using System;
using System.Collections.Generic;
using Game.Enemies;
using Game.Player;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// 부채꼴 연속 베기 (화산십이검). 콤보 동안 타격마다 지금 위치 · 방향으로 새로 판정해, 움직이면 부채꼴도 따라간다.
    /// 데미지는 콤보 시작 때 잡아 두어 콤보 중 레벨업해도 이전 수치로 끝난다.
    /// </summary>
    public class SweepWeapon : Weapon<SweepWeaponData>
    {
        readonly List<Enemy> targets = new();
        PlayerFacing facing;
        SweepEffect effect;

        float elapsed;
        int hitsDone;
        float comboDamage;

        /// <summary>(타격 번호 0~, 이번 타격에 맞은 적 수)</summary>
        public event Action<int, int> Struck;

        public SweepEffect Effect => effect;

        protected override void OnInit()
        {
            facing = GetComponent<PlayerFacing>();
            if (Data.effectPrefab != null)
            {
                // 플레이어 자식이라 위치는 따라가고 회전만 맞춘다
                effect = Instantiate(Data.effectPrefab, transform);
                effect.transform.localPosition = OriginOffset; // 피벗(검이 모이는 지점) = 무기 원점
                effect.Build(Data.radius, Data.angle, Data.comboDuration);
                effect.gameObject.SetActive(false);
            }
        }

        Vector2 FacingDirection => facing != null ? facing.Direction : PlayerFacing.Initial;

        protected override bool TryStartAttack()
        {
            elapsed = 0f;
            hitsDone = 0;
            comboDamage = Data.GetDamage(Level);
            if (effect != null)
                effect.gameObject.SetActive(true);
            return true;
        }

        protected override float AttackRemainingRatio => Data.comboDuration > 0f ? 1f - elapsed / Data.comboDuration : 0f;

        protected override bool TickAttack(float dt)
        {
            elapsed += dt;
            float interval = Data.comboDuration / Data.hitCount;
            while (hitsDone < Data.hitCount && elapsed >= hitsDone * interval)
            {
                Strike(hitsDone);
                hitsDone++;
            }

            if (effect != null)
                effect.Face(FacingDirection);

            if (hitsDone < Data.hitCount || elapsed < Data.comboDuration)
                return false;

            if (effect != null)
                effect.gameObject.SetActive(false);
            return true;
        }

        void Strike(int index)
        {
            Vector2 origin = Origin;
            var direction = FacingDirection;

            // 처치되면 레지스트리에서 빠지므로 복사본을 돌며 판정
            targets.Clear();
            targets.AddRange(EnemyRegistry.Active);

            int hitEnemies = 0;
            foreach (var enemy in targets)
            {
                if (enemy == null || !enemy.IsAlive)
                    continue;
                if (!IsInFan(origin, direction, Data.radius, Data.angle, enemy.transform.position))
                    continue;
                enemy.TakeDamage(comboDamage);
                hitEnemies++;
            }

            if (effect != null)
                effect.Flash();
            Struck?.Invoke(index, hitEnemies);
        }

        /// <summary>point가 origin에서 direction을 중심으로 한 부채꼴(반경, 전체 각도) 안에 있는가.</summary>
        public static bool IsInFan(Vector2 origin, Vector2 direction, float radius, float angle, Vector2 point)
        {
            var offset = point - origin;
            // 제곱끼리 비교해 제곱근 계산을 피한다
            if (offset.sqrMagnitude > radius * radius)
                return false;
            if (offset.sqrMagnitude < 0.0001f)
                return true; // 플레이어와 겹친 적도 맞는다
            // 바라보는 방향과 적 방향 사이 각이 부채꼴 반각 이하면 안쪽
            return Vector2.Angle(direction, offset) <= angle * 0.5f;
        }
    }
}
