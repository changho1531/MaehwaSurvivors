using Game.Enemies;

namespace Game.Audio
{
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
