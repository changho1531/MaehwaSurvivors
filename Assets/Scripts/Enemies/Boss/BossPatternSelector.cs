using System.Collections.Generic;

namespace Game.Enemies.Boss
{
    /// <summary>
    /// 패턴 고르기 규칙.
    /// 후보 = 쿨타임 끝 + 거리·페이즈 조건. 직전 패턴은 대안이 있을 때만 뺀다. 순수 규칙이라 EditMode에서 검증한다.
    /// </summary>
    public static class BossPatternSelector
    {
        public static BossPattern Choose(IReadOnlyList<BossPattern> patterns, int phase, float distance, BossPattern last, float roll, List<BossPattern> buffer)
        {
            buffer.Clear();
            foreach (var pattern in patterns)
                if (pattern.CanUse(phase, distance))
                    buffer.Add(pattern);
            if (buffer.Count == 0)
                return null;
            if (buffer.Count > 1 && last != null)
                buffer.Remove(last);

            int index = (int)(roll * buffer.Count);
            if (index >= buffer.Count)
                index = buffer.Count - 1;
            return buffer[index];
        }
    }
}
