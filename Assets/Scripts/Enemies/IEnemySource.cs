using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// 적을 꺼내 주는 쪽 (스포너).
    /// 적이 다른 적을 부를 때 스포너 클래스를 몰라도 풀·상한·속도 규칙을 따르게 하는 창구
    /// </summary>
    public interface IEnemySource
    {
        /// <summary>center 주변 radius 안에 prefab 1마리.</summary>
        Enemy SpawnNear(Enemy prefab, Vector2 center, float radius);
    }
}
