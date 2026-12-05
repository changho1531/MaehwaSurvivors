using Game.Weapons;

namespace Game.Audio
{
    // 최대 레벨에서 꺼지며 실제로 회복했으면 꺼짐 대신 회복 소리
    public class ShieldSounds : WeaponTypeSounds<ShieldWeapon>
    {
        protected override void Bind(ShieldWeapon weapon)
        {
            weapon.ShieldStarted += OnStarted;
            weapon.ShieldEnded += OnEnded;
        }

        protected override void Unbind(ShieldWeapon weapon)
        {
            weapon.ShieldStarted -= OnStarted;
            weapon.ShieldEnded -= OnEnded;
        }

        static void OnStarted(float reduction, float duration) => Play(SoundId.Weapon_ShieldOn);
        static void OnEnded(float healed) => Play(healed > 0f ? SoundId.Weapon_Heal : SoundId.Weapon_ShieldOff);
    }
}
