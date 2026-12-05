using System;

namespace Game.Player
{
    /// <summary>HP 규칙만 담은 순수 클래스. 무적 시간 없음: 포위당하면 빠르게 무너지는 긴장감이 의도.</summary>
    public class Health
    {
        public float Max { get; }
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;

        public Health(float max)
        {
            Max = Math.Max(1f, max);
            Current = Max;
        }

        /// <summary>
        /// 데미지 적용.
        /// justDied는 처음 0이 될 때만 true → 같은 프레임 여러 데미지에도 사망 처리는 1회
        /// </summary>
        public bool TryDamage(float amount, out bool justDied)
        {
            justDied = false;
            if (IsDead || amount <= 0f)
                return false;

            Current = Math.Max(0f, Current - amount);
            justDied = IsDead;
            return true;
        }

        /// <summary>
        /// 회복하고 실제로 찬 양을 돌려준다.
        /// 실제로 찬 양. 죽었으면 되살리지 않는다
        /// </summary>
        public float Heal(float amount)
        {
            if (IsDead || amount <= 0f)
                return 0f;

            float before = Current;
            Current = Math.Min(Max, Current + amount);
            return Current - before;
        }
    }
}
