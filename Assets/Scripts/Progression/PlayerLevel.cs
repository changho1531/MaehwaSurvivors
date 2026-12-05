using System;
using UnityEngine;

namespace Game.Progression
{
    // 계산은 XpProgress에 맡기고 이벤트로 알리기만 한다. HUD와 레벨업 흐름은 서로를 모른다.
    public class PlayerLevel : MonoBehaviour
    {
        [SerializeField] LevelCurve curve;

        XpProgress progress;

        // 성장 완료 시 (필요, 필요)로 꽉 찬 값
        public event Action<int, int> XpChanged;

        public event Action<int> LeveledUp;

        public event Action Maxed;

        public event Action<int> XpAdded;

        public int Level => Progress.Level;
        public int CurrentXp => Progress.CurrentXp;
        public int RequiredXp => Progress.RequiredXp;
        public int PendingLevelUps => Progress.PendingLevelUps;
        public bool IsMaxed => Progress.IsMaxed;

        XpProgress Progress => progress ??= new XpProgress(level => curve != null ? curve.GetRequiredXp(level) : 1);

        public void AddXp(int amount)
        {
            if (IsMaxed || amount <= 0)
                return;

            int gained = Progress.AddXp(amount);
            XpAdded?.Invoke(amount);
            XpChanged?.Invoke(CurrentXp, RequiredXp);
            if (gained > 0)
                LeveledUp?.Invoke(gained);
        }

        public int ConsumePending() => Progress.ConsumePending();

        public void DiscardPending() => Progress.DiscardPending();

        public void MarkMaxed()
        {
            if (IsMaxed)
                return;
            Progress.MarkMaxed();
            XpChanged?.Invoke(RequiredXp, RequiredXp);
            Maxed?.Invoke();
        }
    }
}
