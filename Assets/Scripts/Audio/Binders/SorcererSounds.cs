using Game.Enemies;
using UnityEngine;

namespace Game.Audio
{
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
