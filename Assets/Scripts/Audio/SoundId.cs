namespace Game.Audio
{
    // 이름 = 파일 이름에서 "SFX_"를 뺀 것. enum이라 오타가 컴파일 오류로 잡힌다.
    public enum SoundId
    {
        None = 0,
        Weapon_SwordQi,
        Weapon_TwelveSlash,
        Weapon_Slam,
        Weapon_RainStart,
        Weapon_RainBurst,
        Weapon_ShieldOn,
        Weapon_ShieldOff,
        Weapon_Heal,
        Weapon_StepBoost,
        Enemy_Hit,
        Enemy_Die,
        Player_Hurt,
        Player_Death,
        Archer_Shoot,
        Sorcerer_Cast,
        Sorcerer_Summon,
        Curse_Applied,
        Xp_Pickup,
        LevelUp,
        Card_Appear,
        Card_Select,
        Skill_Max,
        Growth_Complete,
        UI_Click,
        UI_Pause,
        UI_Resume,
        Wave_Change,
        BossSummon_Button,
        Boss_Appear,
        Boss_Telegraph,
        Boss_Swing,
        Boss_Charge,
        Boss_BloodOrb,
        Boss_Slam,
        Boss_Spin,
        Boss_PhaseTwo,
        Boss_Death,
        Result_Clear,
        Result_GameOver,
    }

    public enum SoundCategory
    {
        Combat,
        UI,
        Result,
    }
}
