using Game.Enemies;
using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>OVERWHELMED: 화면 안 적이 기준 수 이상인 상태가 기준 시간 넘게 지속 (중). 기준 아래로 내려갔다가 다시 쌓여야 다시 감지.</summary>
    public class OverwhelmedTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.OVERWHELMED;
        protected override DialoguePriority Priority => DialoguePriority.Mid;

        float heldFor;
        bool raised;

        void Update()
        {
            float dt = Time.deltaTime; // 게임 시간: 일시정지 · 카드 화면 동안은 지속 시간도 멈춘다
            if (!Director.IsOn || dt <= 0f)
                return;

            int visible = 0;
            foreach (var enemy in EnemyRegistry.Active)
                if (enemy != null && enemy.IsAlive && ScreenCheck.IsVisible(enemy.transform.position))
                    visible++;

            if (visible < Settings.overwhelmedCount)
            {
                heldFor = 0f;
                raised = false;
                return;
            }
            heldFor += dt;
            if (!raised && heldFor > Settings.overwhelmedSeconds)
            {
                raised = true;
                Raise($"화면 안 적 {visible}마리");
            }
        }
    }
}
