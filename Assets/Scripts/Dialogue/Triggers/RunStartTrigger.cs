namespace Game.Dialogue
{
    /// <summary>RUN_START: 게임 시작 직후 1회 (낮음).</summary>
    public class RunStartTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.RUN_START;
        protected override DialoguePriority Priority => DialoguePriority.Low;

        void Start() => Raise();
    }
}
