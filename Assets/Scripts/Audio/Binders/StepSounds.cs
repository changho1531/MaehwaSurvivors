using Game.Weapons;

namespace Game.Audio
{
    /// <summary>매화보 소리 연결부: 최대 레벨 무피격 가속이 켜지는 순간.</summary>
    public class StepSounds : WeaponTypeSounds<MovementPassive>
    {
        protected override void Bind(MovementPassive weapon) => weapon.BoostChanged += OnBoostChanged;
        protected override void Unbind(MovementPassive weapon) => weapon.BoostChanged -= OnBoostChanged;

        static void OnBoostChanged(bool on)
        {
            if (on)
                Play(SoundId.Weapon_StepBoost);
        }
    }
}
