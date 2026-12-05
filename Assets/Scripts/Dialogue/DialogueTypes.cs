using System;
using System.Collections.Generic;

namespace Game.Dialogue
{
    public enum DialoguePriority { Low, Mid, High }

    // 이름 그대로 JSON에 들어가고 서버가 뜻풀이 문장으로 바꾼다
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

    // 필드 이름이 서버 DialogueRequest(record)와 같아야 한다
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

    [Serializable]
    public class SkillEntry
    {
        public string name;
        public int level;
    }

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

    public interface IDialogueClient
    {
        void Send(DialogueRequest request, Action<DialogueResult> done);
    }
}
