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
                // 받아들여졌을 때만 "봤음"으로 — 보스가 조기 소환 대사 응답을 기다리는 사이 들어오면 버려지고 영영 말하지 못했다.
                // 화면 안에 있는 동안은 다음 기회(간격이 지난 뒤)에 다시 시도한다
                if (Raise(entry.label))
                    seen.Add(enemy.Data);
            }
        }
    }
}
