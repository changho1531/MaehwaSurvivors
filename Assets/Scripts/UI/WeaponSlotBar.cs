using System.Collections.Generic;
using Game.Weapons;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// HUD 무기 슬롯 6칸 (좌측 하단). 표시만 한다:
    /// 무기의 GetSlotState()만 읽어 그리므로 종류별 분기가 없고 새 무기가 생겨도 그대로다.
    /// </summary>
    public class WeaponSlotBar : MonoBehaviour
    {
        [SerializeField] WeaponInventory inventory;
        [Header("※ 7-J 배치표 예시값")]
        [SerializeField, Min(1)] int slotCount = 6;
        [SerializeField, Min(8f)] float slotSize = 56f;
        [SerializeField, Min(0f)] float spacing = 6f;
        [SerializeField, Min(0f)] float flashSeconds = 0.3f;
        [Tooltip("비우면 공용 글꼴(UiFont)")]
        [SerializeField] Font font;

        readonly List<WeaponSlotView> views = new();
        readonly Dictionary<Weapon, WeaponSlotView> byWeapon = new();
        int filled;

        public IReadOnlyList<WeaponSlotView> Views => views;

        void Awake()
        {
            if (font == null)
                font = UiFont.Body;
            for (int i = 0; i < slotCount; i++)
            {
                var go = new GameObject($"Slot{i}", typeof(RectTransform));
                var rect = (RectTransform)go.transform;
                rect.SetParent(transform, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                rect.anchoredPosition = new Vector2(i * (slotSize + spacing), 0f);
                var view = go.AddComponent<WeaponSlotView>();
                view.Build(slotSize, font, flashSeconds);
                views.Add(view);
            }
        }

        void OnEnable()
        {
            if (inventory == null)
                return;
            inventory.WeaponAcquired += OnAcquired;
            inventory.WeaponUpgraded += OnUpgraded;
            // 시작 무기는 이미 지급됐을 수 있어 지금 가진 것부터 채운다
            foreach (var weapon in inventory.Owned)
                OnAcquired(weapon);
        }

        void OnDisable()
        {
            if (inventory == null)
                return;
            inventory.WeaponAcquired -= OnAcquired;
            inventory.WeaponUpgraded -= OnUpgraded;
        }

        void OnAcquired(Weapon weapon)
        {
            if (byWeapon.ContainsKey(weapon) || filled >= views.Count)
                return;
            var view = views[filled++];
            view.Assign(weapon);
            byWeapon.Add(weapon, view);
        }

        void OnUpgraded(Weapon weapon, int level)
        {
            if (!byWeapon.TryGetValue(weapon, out var view))
                return;
            view.RefreshLevel();
            view.Flash();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var pair in byWeapon)
            {
                if (pair.Key == null)
                    continue;
                var state = pair.Key.GetSlotState();
                pair.Value.Refresh(state, dt);
            }
        }
    }
}
