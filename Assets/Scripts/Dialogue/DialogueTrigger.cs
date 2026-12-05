using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>
    /// 상황 감지기 공통 틀. 상황 1종 = 클래스 1개로, 기존 이벤트를 듣기만 하고 Director에 알린다.
    /// 새 상황은 상속 클래스 하나 + 서버 SITUATIONS 한 줄로 추가한다 (OCP).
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

        /// <summary>요청 대기열에 들어갔으면 true</summary>
        protected bool Raise(string detail = null) => Director.Report(Situation, Priority, detail);
    }
}
