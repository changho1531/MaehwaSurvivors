using UnityEngine;

namespace Game.Enemies
{
    // 적이 다른 적을 부를 때 스포너 클래스를 몰라도 풀·상한·속도 규칙을 따르게 하는 창구
    public interface IEnemySource
    {
        // 상한에 닿으면 null
        Enemy SpawnNear(Enemy prefab, Vector2 center, float radius);
    }
}
