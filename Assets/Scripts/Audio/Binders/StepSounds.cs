using Game.Weapons;

namespace Game.Audio
{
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
