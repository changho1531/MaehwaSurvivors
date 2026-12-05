using Game.Weapons;

namespace Game.Audio
{
    /// <summary>화산십이검 소리 연결부: 베기마다 1번.</summary>
    public class TwelveSlashSounds : WeaponTypeSounds<SweepWeapon>
    {
        protected override void Bind(SweepWeapon weapon) => weapon.Struck += OnStruck;
        protected override void Unbind(SweepWeapon weapon) => weapon.Struck -= OnStruck;
        static void OnStruck(int index, int hits) => Play(SoundId.Weapon_TwelveSlash);
    }
}
