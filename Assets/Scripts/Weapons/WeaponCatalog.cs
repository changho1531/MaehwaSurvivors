using System.Collections.Generic;
using UnityEngine;

namespace Game.Weapons
{
    // 무기 추가 = 목록에 에셋 추가
    [CreateAssetMenu(menuName = "Game/Weapons/Weapon Catalog", fileName = "WeaponCatalog")]
    public class WeaponCatalog : ScriptableObject
    {
        public List<WeaponData> weapons = new();
    }
}
