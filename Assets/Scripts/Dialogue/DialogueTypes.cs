using System;
using System.Collections.Generic;

namespace Game.Dialogue
{
    /// <summary>같은 프레임에 상황이 겹칠 때 무엇을 말할지 정하는 순서. 위기(포위 · 체력)가 높다.</summary>
    public enum DialoguePriority { Low, Mid, High }

    /// <summary>서버에 보내는 상황 코드. 이름 그대로 JSON에 들어가고, 서버가 뜻풀이 문장으로 바꾼다.</summary>
    public enum DialogueSituation
    {
        SKILL_PICKED,  // 레벨업 카드 선택이 끝남
        ELITE_SEEN,    // 저주술사 · 보스 첫 조우
        OVERWHELMED,   // 화면 안 적이 많이 쌓임
        SURROUNDED,    // 몸에 닿은 적이 많음
        LOW_HP,        // 체력 위험
        SKILL_MAXED,   // 무공 하나 최대 레벨
        ALL_MAXED,     // 모든 무공 최대 레벨
        RUN_START,     // 게임 시작
        BOSS_SUMMONED, // 보스 조기 소환
    }

    /// <summary>
    /// [흐름 ④] Unity → 서버 요청 JSON. JsonUtility가 필드 이름 그대로 직렬화한다.
    /// 필드 이름이 서버의 DialogueRequest(Java record)와 같아야 한다.
    /// </summary>
    [Serializable]
    public class DialogueRequest
    {
        public string runId;              // 한 판 ID → 서버 Chat Memory 대화 ID
        public string speaker = "player";
        public string situation;
        public int hpPercent;
        public int elapsedSec;
        public int playerLevel;
        public List<SkillEntry> skills = new();
        public string detail;             // "닿은 적 5마리", 강적 이름 등
    }

    [Serializable]
    public class SkillEntry
    {
        public string name;
        public int level;
    }

    /// <summary>서버 → Unity 응답 JSON: {"line": "..."}</summary>
    [Serializable]
    public class DialogueLine
    {
        public string line;
    }

    /// <summary>통신 결과: 성공이면 Line, 실패면 Error(콘솔에 남길 이유).</summary>
    public readonly struct DialogueResult
    {
        public readonly string Line;
        public readonly string Error;
        public bool Success => Error == null;

        DialogueResult(string line, string error)
        {
            Line = line;
            Error = error;
        }

        public static DialogueResult Ok(string line) => new(line, null);
        public static DialogueResult Fail(string error) => new(null, error);
    }

    /// <summary>서버 통신 창구. 진짜는 DialogueClient, 테스트는 가짜 구현을 넣어 서버 없이 규칙을 검증한다.</summary>
    public interface IDialogueClient
    {
        void Send(DialogueRequest request, Action<DialogueResult> done);
    }
}
