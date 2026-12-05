using System;

namespace Game.Progression
{
    // 경험치·레벨 계산만 하는 순수 클래스. 여러 레벨이 한 번에 올라도 초과분을 이월하고 오른 횟수를 대기로 쌓는다.
    public class XpProgress
    {
        readonly Func<int, int> requiredXpForLevel;

        public int Level { get; private set; } = 1;
        public int CurrentXp { get; private set; }
        public int RequiredXp => requiredXpForLevel(Level);
        public int PendingLevelUps { get; private set; }

        public bool IsMaxed { get; private set; }

        public XpProgress(Func<int, int> requiredXpForLevel)
        {
            this.requiredXpForLevel = requiredXpForLevel;
        }

        public int AddXp(int amount)
        {
            if (IsMaxed || amount <= 0)
                return 0;

            CurrentXp += amount;
            int gained = 0;
            while (CurrentXp >= RequiredXp)
            {
                CurrentXp -= RequiredXp;
                Level++;
                gained++;
            }

            PendingLevelUps += gained;
            return gained;
        }

        public int ConsumePending()
        {
            if (PendingLevelUps > 0)
                PendingLevelUps--;
            return PendingLevelUps;
        }

        public void DiscardPending()
        {
            PendingLevelUps = 0;
        }

        public void MarkMaxed()
        {
            IsMaxed = true;
            PendingLevelUps = 0;
        }
    }
}
