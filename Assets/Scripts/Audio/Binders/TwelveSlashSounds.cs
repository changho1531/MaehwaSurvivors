using Game.Weapons;

namespace Game.Audio
{
    /// <summary>화산십이검: 베기마다 (최대 레벨 연속 베기도 한 번씩).</summary>
    public class TwelveSlashSounds : WeaponTypeSounds<SweepWeapon>
    {
        protected override void Bind(SweepWeapon weapon) => weapon.Struck += OnStruck;
        protected override void Unbind(SweepWeapon weapon) => weapon.Struck -= OnStruck;
        static void OnStruck(int index, int hits) => Play(SoundId.Weapon_TwelveSlash);
    }
}
