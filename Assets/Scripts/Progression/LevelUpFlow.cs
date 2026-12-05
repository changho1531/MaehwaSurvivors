using System;
using System.Collections.Generic;
using Game.Core;
using Game.Weapons;
using UnityEngine;

namespace Game.Progression
{
    /// <summary>레벨업 카드 1장의 내용. 보유 중이면 강화, 미보유면 신규 획득.</summary>
    public readonly struct LevelUpCard
    {
        public readonly WeaponData Weapon;
        public readonly bool IsNew;
        public readonly int NextLevel;

        public LevelUpCard(WeaponData weapon, bool isNew, int nextLevel)
        {
            Weapon = weapon;
            IsNew = isNew;
            NextLevel = nextLevel;
        }
    }

    /// <summary>
    /// [FSM + 이벤트] 레벨업 → 카드 선택 → Play 복귀. 대기 레벨업이 남으면 LevelUp 상태에서 다음 카드를 바로 뽑는다.
    /// 카드가 뜰 때마다 잠깐 입력을 잠가 연타로 잘못 고르는 것을 막는다. 화면은 카드 UI가 이벤트를 구독해 그린다.
    /// </summary>
    public class LevelUpFlow : MonoBehaviour
    {
        [SerializeField] PlayerLevel playerLevel;
        [SerializeField] WeaponInventory inventory;
        [SerializeField] XpSettings settings;
        [Tooltip("※ 예시값. 한 번에 보여 줄 카드 수")]
        [SerializeField, Min(1)] int cardsPerLevelUp = 2;

        readonly List<WeaponData> candidates = new();
        readonly List<WeaponData> picked = new();
        readonly List<LevelUpCard> cards = new();
        readonly System.Random random = new();
        float inputUnlockTime;

        /// <summary>새 카드가 뽑혔다. 카드 UI가 구독한다.</summary>
        public event Action<IReadOnlyList<LevelUpCard>> CardsShown;

        /// <summary>다음 카드·닫힘보다 먼저 온다 (선택 연출용)</summary>
        public event Action<int> CardChosen;

        /// <summary>카드 선택이 모두 끝나 Play로 돌아간다.</summary>
        public event Action ChoiceClosed;

        public IReadOnlyList<LevelUpCard> CurrentCards => cards;
        public bool IsAwaitingChoice { get; private set; }
        // 일시정지 화면이 덮여 있으면 화면 가림과 별개로 로직에서도 막는다
        public bool CanAcceptChoice => IsAwaitingChoice && Time.unscaledTime >= inputUnlockTime
            && GameManager.IsIn(GameState.LevelUp);

        void OnEnable()
        {
            playerLevel.LeveledUp += OnLeveledUp;
            if (GameManager.Current != null)
                GameManager.Current.StateMachine.StateChanged += OnStateChanged;
        }

        void OnDisable()
        {
            playerLevel.LeveledUp -= OnLeveledUp;
            if (GameManager.Current != null)
                GameManager.Current.StateMachine.StateChanged -= OnStateChanged;
        }

        void OnStateChanged(GameState previous, GameState next)
        {
            // 일시정지 → 재개: 카드는 다시 뽑지 않고(꼼수 방지), 재개 클릭이 카드를 고르지 않게 입력 잠금을 다시 건다
            if (previous == GameState.Pause && next == GameState.LevelUp && IsAwaitingChoice)
                LockInput();
        }

        void LockInput() => inputUnlockTime = Time.unscaledTime + settings.cardInputLockSeconds;

        void OnLeveledUp(int gained)
        {
            if (IsAwaitingChoice)
                return; // 이미 표시 중이면 대기 횟수만 늘어난 것

            if (!GameManager.TryChangeState(GameState.LevelUp))
                return;
            ShowNextCards();
        }

        void ShowNextCards()
        {
            inventory.GetCandidates(candidates);
            if (candidates.Count == 0)
            {
                // 고를 카드가 없으면 남은 대기를 버리고 복귀
                playerLevel.DiscardPending();
                Close();
                return;
            }

            CardPicker.Pick(candidates, cardsPerLevelUp, random, picked);
            cards.Clear();
            foreach (var weapon in picked)
            {
                int level = inventory.GetLevel(weapon);
                cards.Add(new LevelUpCard(weapon, level == 0, level + 1));
            }

            IsAwaitingChoice = true;
            LockInput();
            CardsShown?.Invoke(cards);
        }

        /// <summary>카드 선택. 입력 잠금 중이거나 잘못된 번호면 무시하고 false.</summary>
        public bool Choose(int index)
        {
            if (!CanAcceptChoice || index < 0 || index >= cards.Count)
                return false;

            CardChosen?.Invoke(index); // 카드 내용이 바뀌기 전에 알린다 (연출이 고른 카드를 복사하게)
            inventory.Apply(cards[index].Weapon);

            if (playerLevel.ConsumePending() > 0)
            {
                ShowNextCards();
                return true;
            }

            Close();
            return true;
        }

        void Close()
        {
            IsAwaitingChoice = false;
            cards.Clear();
            ChoiceClosed?.Invoke();
            GameManager.TryChangeState(GameState.Play);
        }
    }
}
