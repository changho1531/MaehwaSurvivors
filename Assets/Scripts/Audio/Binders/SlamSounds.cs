using Game.Weapons;

namespace Game.Audio
{
    public class SlamSounds : WeaponTypeSounds<SlamWeapon>
    {
        protected override void Bind(SlamWeapon weapon) => weapon.Slammed += OnSlammed;
        protected override void Unbind(SlamWeapon weapon) => weapon.Slammed -= OnSlammed;
        static void OnSlammed(int hits) => Play(SoundId.Weapon_Slam);
    }
}
