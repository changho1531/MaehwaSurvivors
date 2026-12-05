using System;
using System.Collections.Generic;

namespace Game.Dialogue
{
    /// <summary>같은 프레임에 상황이 겹칠 때 무엇을 말할지 정하는 순서. 위기(포위 · 체력)가 높다.</summary>
    public enum DialoguePriority { Low, Mid, High }

    /// <summary>
    /// 서버에 보내는 상황 코드.
    /// 이름 그대로 JSON에 들어가고 서버가 뜻풀이 문장으로 바꾼다
    /// </summary>
    public enum DialogueSituation
    {
        SKILL_PICKED,
        ELITE_SEEN,
        OVERWHELMED,
        SURROUNDED,
        LOW_HP,
        SKILL_MAXED,
        ALL_MAXED,
        RUN_START,
        BOSS_SUMMONED,
    }

    /// <summary>Unity → 서버 요청 JSON. 필드 이름이 서버 DialogueRequest(record)와 같아야 한다.</summary>
    [Serializable]
    public class DialogueRequest
    {
        public string runId; // 서버 Chat Memory 대화 ID
        public string speaker = "player";
        public string situation;
        public int hpPercent;
        public int elapsedSec;
        public int playerLevel;
        public List<SkillEntry> skills = new();
        public string detail;
    }

    /// <summary>요청에 담는 무공 이름과 레벨.</summary>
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
