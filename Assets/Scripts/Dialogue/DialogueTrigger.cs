using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>
    /// [흐름 ①] 상황 감지기의 공통 틀 (템플릿). 상황 1종 = 클래스 1개.
    /// 기존 게임 이벤트 · 상태를 '듣기만' 하고 "지금 이 상황이 생겼다"만 판단해 Director에 알린다 (Observer).
    /// 그래서 게임 코어 코드는 대사 기능이 있는지도 모른다.
    ///
    /// 새 상황 추가 = 이 클래스를 상속한 클래스 하나를 DialogueDirector 오브젝트에 붙이고,
    /// 서버 DialoguePrompts.SITUATIONS에 설명 한 줄. 기존 코드는 안 고친다 (개방-폐쇄 원칙, 무기 추가와 같은 방식).
    /// </summary>
    [RequireComponent(typeof(DialogueDirector))]
    public abstract class DialogueTrigger : MonoBehaviour
    {
        protected DialogueDirector Director { get; private set; }
        protected DialogueSettings Settings => Director.Settings;

        /// <summary>서버에 보낼 상황 코드</summary>
        protected abstract DialogueSituation Situation { get; }
        /// <summary>같은 프레임에 여러 상황이 겹치면 높은 쪽이 이긴다</summary>
        protected abstract DialoguePriority Priority { get; }

        protected virtual void Awake() => Director = GetComponent<DialogueDirector>();

        /// <summary>상황 발생을 알린다. 요청 대기열에 들어갔으면 true (간격 · 대기 중이면 false).</summary>
        protected bool Raise(string detail = null) => Director.Report(Situation, Priority, detail);
    }
}
