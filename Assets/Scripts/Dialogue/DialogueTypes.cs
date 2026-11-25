using System;
using System.Collections.Generic;

namespace Game.Dialogue
{
    public enum DialoguePriority { Low, Mid, High }

    /// <summary>서버에 보내는 상황 이름 (13절 상황 표). 이름 그대로 JSON에 들어간다.</summary>
    public enum DialogueSituation
    {
        SKILL_PICKED, ELITE_SEEN, OVERWHELMED, SURROUNDED, LOW_HP, SKILL_MAXED, ALL_MAXED, RUN_START, BOSS_SUMMONED
    }

    /// <summary>Unity → 서버 요청 JSON (13절 "주고받는 데이터"). JsonUtility가 필드 이름 그대로 직렬화한다.</summary>
    [Serializable]
    public class DialogueRequest
    {
        public string runId;
        public string speaker = "player";
        public string situation;
        public int hpPercent;
        public int elapsedSec;
        public int playerLevel;
        public List<SkillEntry> skills = new();
        public string detail;
    }

    [Serializable]
    public class SkillEntry
    {
        public string name;
        public int level;
    }

    /// <summary>서버 → Unity 응답 JSON.</summary>
    [Serializable]
    public class DialogueLine
    {
        public string line;
    }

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

    /// <summary>서버 통신 창구. 테스트는 가짜 구현을 넣어 서버 없이 규칙을 검증한다.</summary>
    public interface IDialogueClient
    {
        void Send(DialogueRequest request, Action<DialogueResult> done);
    }
}
