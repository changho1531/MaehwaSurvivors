namespace Game.Audio
{
    /// <summary>
    /// 효과음 ID (설계서 7-L절 효과음 목록). 이름은 파일 이름에서 "SFX_"를 뺀 것과 같다.
    /// 문자열 대신 enum이라 오타가 컴파일 오류로 잡히고, 인스펙터에서 목록으로 고를 수 있다.
    /// 새 소리 = 여기 한 줄 + SoundLibrary 항목 하나 + 연결부에서 Play 한 줄.
    /// </summary>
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

    /// <summary>소리 분류. 일시정지 · 게임 끝에서 무엇을 남길지 이것으로 정한다 (SoundPolicy).</summary>
    public enum SoundCategory
    {
        /// <summary>전투 · 게임 진행 소리. 일시정지 중에는 멈추고, 게임 오버 · 클리어 뒤에는 새로 나지 않는다</summary>
        Combat,
        /// <summary>버튼 · 카드 · 일시정지 열고 닫기. 언제든 나고, 일시정지 중에도 멈추지 않는다</summary>
        UI,
        /// <summary>결과 화면 소리. 게임이 끝난 뒤에도 난다</summary>
        Result,
    }
}
