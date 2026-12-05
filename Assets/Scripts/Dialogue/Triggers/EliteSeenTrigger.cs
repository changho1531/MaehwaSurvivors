using System.Collections.Generic;
using Game.Enemies;

namespace Game.Dialogue
{
    /// <summary>ELITE_SEEN: 특수몹 · 보스가 화면에 처음 들어옴 (높음).</summary>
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
                // 받아들여졌을 때만 "봤음"으로 — 아니면 다른 대사를 기다리는 사이 버려져 영영 말하지 못한다
                if (Raise(entry.label))
                    seen.Add(enemy.Data);
            }
        }
    }
}
