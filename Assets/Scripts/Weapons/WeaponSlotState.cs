namespace Game.Weapons
{
    // 무기가 자기 상태를 이 값으로 알려 주고 UI는 이것만 그린다
    public readonly struct WeaponSlotState
    {
        // 0 → 1 (1 = 준비 완료)
        public readonly float CooldownProgress;
        public readonly bool IsActive;
        // 1 → 0
        public readonly float ActiveRemaining;
        // 매화보 최대 레벨 가속
        public readonly bool IsHighlighted;

        public WeaponSlotState(float cooldownProgress, bool isActive, float activeRemaining, bool isHighlighted)
        {
            CooldownProgress = cooldownProgress;
            IsActive = isActive;
            ActiveRemaining = activeRemaining;
            IsHighlighted = isHighlighted;
        }

        public float CooldownCover => IsActive ? 0f : 1f - CooldownProgress;
    }
}
