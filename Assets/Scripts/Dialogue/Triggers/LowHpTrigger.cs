namespace Game.Dialogue
{
    /// <summary>LOW_HP: 체력이 기준 아래로 처음 떨어짐 (높음). 기준 위로 회복했다가 다시 떨어지면 다시 1회.</summary>
    public class LowHpTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.LOW_HP;
        protected override DialoguePriority Priority => DialoguePriority.High;

        bool below;

        void OnEnable()
        {
            if (Director.Health != null)
                Director.Health.HealthChanged += OnHealthChanged;
        }

        void OnDisable()
        {
            if (Director.Health != null)
                Director.Health.HealthChanged -= OnHealthChanged;
        }

        void OnHealthChanged(float current, float max)
        {
            bool nowBelow = max > 0f && current > 0f && current / max < Settings.lowHpRatio;
            if (nowBelow && !below)
                Raise();
            below = nowBelow;
        }
    }
}
