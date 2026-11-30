using Game.Enemies;
using Game.Weapons;

namespace Game.Audio
{
    /// <summary>매화검기 발사 (여러 발이면 간격 ※0.05초로 묶인다).</summary>
    public class SwordQiSounds : WeaponTypeSounds<ProjectileWeapon>
    {
        protected override void Bind(ProjectileWeapon weapon) => weapon.Fired += OnFired;
        protected override void Unbind(ProjectileWeapon weapon) => weapon.Fired -= OnFired;
        static void OnFired(Projectile projectile, Enemy target) => Play(SoundId.Weapon_SwordQi);
    }
}
