using Game.Enemies;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>저주술사: 저주 장판 시전 · 도병 소환 (둘 다 화면 안에서만 일어난다, 8-B).</summary>
    public class SorcererSounds : EnemyTypeSounds<SorcererBehaviour>
    {
        protected override void Bind(SorcererBehaviour sorcerer)
        {
            sorcerer.ZoneCast += OnCast;
            sorcerer.Summoned += OnSummoned;
        }

        protected override void Unbind(SorcererBehaviour sorcerer)
        {
            sorcerer.ZoneCast -= OnCast;
            sorcerer.Summoned -= OnSummoned;
        }

        static void OnCast(Vector2 position) => Play(SoundId.Sorcerer_Cast);
        static void OnSummoned(int count) => Play(SoundId.Sorcerer_Summon);
    }
}
