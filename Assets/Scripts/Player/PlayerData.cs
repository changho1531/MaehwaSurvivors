using UnityEngine;

namespace Game.Player
{
    [CreateAssetMenu(menuName = "Game/Player Data", fileName = "PlayerData")]
    public class PlayerData : ScriptableObject
    {
        [Min(1f)] public float maxHp = 100f;
    }
}
