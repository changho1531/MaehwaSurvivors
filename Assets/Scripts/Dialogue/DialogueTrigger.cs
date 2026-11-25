using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>
    /// 상황 감지기 1종 = 클래스 1개 (13절 구조). 기존 이벤트 · 상태를 보고 "지금 이 상황이 생겼다"만 판단해 알린다.
    /// 새 상황은 이 클래스를 상속해 DialogueDirector 오브젝트에 붙이면 끝 — 기존 코드 수정 없음 (무기 추가와 같은 OCP).
    /// </summary>
    [RequireComponent(typeof(DialogueDirector))]
    public abstract class DialogueTrigger : MonoBehaviour
    {
        protected DialogueDirector Director { get; private set; }
        protected DialogueSettings Settings => Director.Settings;

        protected abstract DialogueSituation Situation { get; }
        protected abstract DialoguePriority Priority { get; }

        protected virtual void Awake() => Director = GetComponent<DialogueDirector>();

        /// <summary>알림. 요청 대기열에 들어갔으면 true (간격 · 대기 중이면 false).</summary>
        protected bool Raise(string detail = null) => Director.Report(Situation, Priority, detail);
    }
}
