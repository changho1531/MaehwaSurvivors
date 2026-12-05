using Game.Weapons;

namespace Game.Audio
{
    public class TwelveSlashSounds : WeaponTypeSounds<SweepWeapon>
    {
        protected override void Bind(SweepWeapon weapon) => weapon.Struck += OnStruck;
        protected override void Unbind(SweepWeapon weapon) => weapon.Struck -= OnStruck;
        static void OnStruck(int index, int hits) => Play(SoundId.Weapon_TwelveSlash);
    }
}
