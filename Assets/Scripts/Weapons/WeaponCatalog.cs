using System.Collections.Generic;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>이 빌드에서 등장 가능한 무기 목록.</summary>
    [CreateAssetMenu(menuName = "Game/Weapons/Weapon Catalog", fileName = "WeaponCatalog")]
    public class WeaponCatalog : ScriptableObject
    {
        public List<WeaponData> weapons = new();
    }
}
