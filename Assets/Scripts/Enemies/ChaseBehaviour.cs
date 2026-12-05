using UnityEngine;

namespace Game.Enemies
{
    public class ChaseBehaviour : EnemyBehaviour
    {
        public override void Tick(Transform target, float dt)
        {
            var toTarget = (Vector2)target.position - Body.position;
            Body.linearVelocity = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized * Owner.MoveSpeed : Vector2.zero;
        }
    }
}
