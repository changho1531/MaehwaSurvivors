using Game.Enemies;

namespace Game.Audio
{
    /// <summary>모든 적 공통 소리 연결부: 피격 · 처치. 간격 · 동시 상한은 SoundLibrary가 정한다.</summary>
    public class EnemySounds : EnemyTypeSounds<Enemy>
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            Enemy.Killed += OnKilled;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Enemy.Killed -= OnKilled;
        }

        protected override void Bind(Enemy enemy) => enemy.Damaged += OnDamaged;
        protected override void Unbind(Enemy enemy) => enemy.Damaged -= OnDamaged;

        static void OnDamaged(float amount) => Play(SoundId.Enemy_Hit);
        static void OnKilled(Enemy enemy) => Play(SoundId.Enemy_Die);
    }
}
