using Game.Enemies;
using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>SURROUNDED: 몸에 닿은 적이 기준 마리 이상 (높음). 풀렸다가 다시 생겨야 다시 감지한다.</summary>
    public class SurroundedTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.SURROUNDED;
        protected override DialoguePriority Priority => DialoguePriority.High;

        bool active;

        void Update()
        {
            if (!Director.IsOn || Director.Health == null)
                return;
            int touching = CountWithin(Director.Health.transform.position, Settings.contactDistance);
            bool now = touching >= Settings.surroundedCount;
            if (now && !active)
                Raise($"닿은 적 {touching}마리");
            active = now;
        }

        // 접촉 데미지는 적마다 따로 들어와 "지금 몇 마리가 닿아 있나"가 따로 없으므로 거리로 센다
        static int CountWithin(Vector2 center, float radius)
        {
            float radiusSqr = radius * radius; // 제곱 거리로 비교해 제곱근 계산을 피한다
            int count = 0;
            foreach (var enemy in EnemyRegistry.Active)
            {
                if (enemy == null || !enemy.IsAlive)
                    continue;
                if (((Vector2)enemy.transform.position - center).sqrMagnitude <= radiusSqr)
                    count++;
            }
            return count;
        }
    }
}
