using Game.Player;
using Game.Progression;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// 플레이어 소리 연결부: 피격 · 사망 · 저주 걸림 · 경험치 흡수.
    /// 접촉 피해는 물리 스텝마다 들어오므로 피격음 간격은 SoundLibrary에서 막는다.
    /// </summary>
    public class PlayerSounds : SoundBinder
    {
        [SerializeField] PlayerHealth health;
        [SerializeField] PlayerCurse curse;
        [SerializeField] PlayerLevel level;

        void OnEnable()
        {
            if (health != null)
            {
                health.Damaged += OnDamaged;
                health.Died += OnDied;
            }
            if (curse != null)
                curse.Changed += OnCurseChanged;
            if (level != null)
                level.XpAdded += OnXpAdded;
        }

        void OnDisable()
        {
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
            if (curse != null)
                curse.Changed -= OnCurseChanged;
            if (level != null)
                level.XpAdded -= OnXpAdded;
        }

        static void OnDamaged(float amount) => Play(SoundId.Player_Hurt);
        static void OnDied() => Play(SoundId.Player_Death); // GameOver 전이보다 먼저 와서 전투 소리로도 난다

        // Changed(true)는 처음 걸릴 때만 온다
        static void OnCurseChanged(bool cursed)
        {
            if (cursed)
                Play(SoundId.Curse_Applied);
        }

        static void OnXpAdded(int amount) => Play(SoundId.Xp_Pickup);
    }
}
