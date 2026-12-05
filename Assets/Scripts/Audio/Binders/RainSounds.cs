using Game.Weapons;
using UnityEngine;

namespace Game.Audio
{
    public class RainSounds : WeaponTypeSounds<RainWeapon>
    {
        protected override void Bind(RainWeapon weapon)
        {
            weapon.Cast += OnCast;
            weapon.Exploded += OnExploded;
        }

        protected override void Unbind(RainWeapon weapon)
        {
            weapon.Cast -= OnCast;
            weapon.Exploded -= OnExploded;
        }

        static void OnCast(Vector2 center, bool picked) => Play(SoundId.Weapon_RainStart);
        static void OnExploded(Vector2 position) => Play(SoundId.Weapon_RainBurst);
    }
}
