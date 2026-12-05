using Game.Weapons;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>만천화우 소리 연결부: 암기 비 시작 · 최대 레벨 끝 폭발.</summary>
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
