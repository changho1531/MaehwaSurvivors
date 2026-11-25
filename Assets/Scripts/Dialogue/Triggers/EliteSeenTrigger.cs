using System.Collections.Generic;
using Game.Enemies;

namespace Game.Dialogue
{
    /// <summary>ELITE_SEEN: 특수몹 · 보스가 화면에 처음 들어옴 (높음). 종류마다 한 판 1회. 대상은 설정의 elites 목록.</summary>
    public class EliteSeenTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.ELITE_SEEN;
        protected override DialoguePriority Priority => DialoguePriority.High;

        readonly HashSet<EnemyData> seen = new();

        void Update()
        {
            if (!Director.IsOn)
                return;
            foreach (var enemy in EnemyRegistry.Active)
            {
                if (enemy == null || !enemy.IsAlive || seen.Contains(enemy.Data))
                    continue;
                var entry = Settings.elites.Find(e => e.data == enemy.Data);
                if (entry == null || !ScreenCheck.IsVisible(enemy.transform.position))
                    continue;
                seen.Add(enemy.Data);
                Raise(entry.label);
            }
        }
    }
}
