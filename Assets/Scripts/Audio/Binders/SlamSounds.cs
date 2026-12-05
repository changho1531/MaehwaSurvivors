using Game.Weapons;

namespace Game.Audio
{
    /// <summary>낙매진각 내려찍기 소리 연결부.</summary>
    public class SlamSounds : WeaponTypeSounds<SlamWeapon>
    {
        protected override void Bind(SlamWeapon weapon) => weapon.Slammed += OnSlammed;
        protected override void Unbind(SlamWeapon weapon) => weapon.Slammed -= OnSlammed;
        static void OnSlammed(int hits) => Play(SoundId.Weapon_Slam);
    }
}
