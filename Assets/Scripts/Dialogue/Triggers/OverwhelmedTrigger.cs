using Game.Enemies;
using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>OVERWHELMED: 화면 안 적이 기준 수 이상인 상태가 기준 시간 넘게 지속 (중).</summary>
    public class OverwhelmedTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.OVERWHELMED;
        protected override DialoguePriority Priority => DialoguePriority.Mid;

        float heldFor;
        bool raised;

        void Update()
        {
            float dt = Time.deltaTime; // 게임 시간: 일시정지 중엔 지속 시간도 멈춘다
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
            // 받아들여졌을 때만 "말했음"으로 — 간격에 걸려도 상태가 이어지면 다음 기회에 다시 시도
            if (!raised && heldFor > Settings.overwhelmedSeconds)
                raised = Raise($"화면 안 적 {visible}마리");
        }
    }
}
