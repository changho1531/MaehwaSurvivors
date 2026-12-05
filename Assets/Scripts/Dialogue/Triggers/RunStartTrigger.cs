namespace Game.Dialogue
{
    public class RunStartTrigger : DialogueTrigger
    {
        protected override DialogueSituation Situation => DialogueSituation.RUN_START;
        protected override DialoguePriority Priority => DialoguePriority.Low;

        void Start() => Raise();
    }
}
