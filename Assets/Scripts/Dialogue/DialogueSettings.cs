using System;
using System.Collections.Generic;
using Game.Enemies;
using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>
    /// AI 캐릭터 대사 설정 (ScriptableObject 데이터). 수치를 코드가 아니라 에셋에 두어 인스펙터에서 바로 조정한다.
    /// 모든 수치는 ※ 예시값.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Dialogue Settings", fileName = "DialogueSettings")]
    public class DialogueSettings : ScriptableObject
    {
        [Tooltip("끄면 감지도 요청도 하지 않는다. 게임 동작은 같다")]
        public bool enabled = true;
        public string serverUrl = "http://localhost:8080/dialogue/line";

        [Header("요청 규칙 (실시간 기준)")]
        [Tooltip("마지막 대사가 뜬 뒤 이 시간 안에 생긴 상황은 버린다 (시끄러움 · Groq 한도 방지)")]
        [Min(0f)] public float minIntervalSeconds = 20f;
        [Tooltip("넘으면 요청 취소, 대사 없음 (늦게 온 대사는 상황이 지나가 어색). UnityWebRequest는 초 단위라 올림")]
        [Min(1f)] public float timeoutSeconds = 3f;
        [Tooltip("연속 이 횟수만큼 실패하면")]
        [Min(1)] public int failuresBeforePause = 3;
        [Tooltip("이 시간 동안 요청하지 않는다 (꺼진 서버를 계속 두드리지 않기)")]
        [Min(0f)] public float pauseSeconds = 60f;

        [Header("말풍선 표시 시간 = 기본 + 글자당, 최소~최대 (게임 시간 — 일시정지 중엔 멈춤)")]
        [Min(0f)] public float bubbleBaseSeconds = 1.5f;
        [Min(0f)] public float bubbleSecondsPerChar = 0.08f;
        [Min(0f)] public float bubbleMinSeconds = 2f;
        [Min(0f)] public float bubbleMaxSeconds = 4f;

        [Header("감지 기준")]
        [Tooltip("OVERWHELMED: 화면 안 적이 이 수 이상")]
        [Min(1)] public int overwhelmedCount = 40;
        [Tooltip("OVERWHELMED: 위 상태가 이 시간(게임 시간) 넘게 지속")]
        [Min(0f)] public float overwhelmedSeconds = 5f;
        [Tooltip("SURROUNDED: 몸에 닿은 적이 이 수 이상")]
        [Min(1)] public int surroundedCount = 4;
        [Tooltip("SURROUNDED: 플레이어 중심에서 이 거리 안의 적을 '닿음'으로 센다 (플레이어 반경 + 적 반경 정도)")]
        [Min(0f)] public float contactDistance = 0.8f;
        [Tooltip("LOW_HP: 체력 비율이 이 값 아래로 처음 떨어질 때")]
        [Range(0f, 1f)] public float lowHpRatio = 0.3f;
        [Tooltip("ELITE_SEEN: 첫 조우를 알릴 적 종류와 서버에 보낼 이름")]
        public List<EliteEntry> elites = new();

        [Serializable]
        public class EliteEntry
        {
            public EnemyData data;
            public string label;
        }

        /// <summary>글자 수에 비례한 말풍선 표시 시간. 짧은 말은 빨리, 긴 말은 읽을 시간을 준다.</summary>
        public float BubbleSeconds(int charCount) =>
            Mathf.Clamp(bubbleBaseSeconds + bubbleSecondsPerChar * charCount, bubbleMinSeconds, bubbleMaxSeconds);
    }
}
