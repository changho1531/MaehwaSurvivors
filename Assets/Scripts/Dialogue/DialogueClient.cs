using System;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Game.Dialogue
{
    /// <summary>로컬 대사 서버(Spring Boot)에 비동기 HTTP POST를 보내고 성공/실패만 돌려준다. 화면 처리는 DialogueDirector 몫.</summary>
    public class DialogueClient : IDialogueClient
    {
        readonly string url;
        readonly int timeoutSeconds;

        public DialogueClient(string url, float timeoutSeconds)
        {
            this.url = url;
            // 늦게 온 대사는 상황이 지나간 뒤라 어색하므로 버린다
            this.timeoutSeconds = Mathf.Max(1, Mathf.CeilToInt(timeoutSeconds));
        }

        public void Send(DialogueRequest request, Action<DialogueResult> done)
        {
            string json = JsonUtility.ToJson(request);
            var web = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = timeoutSeconds,
            };
            web.SetRequestHeader("Content-Type", "application/json");

            web.SendWebRequest().completed += _ =>
            {
                var result = ToResult(web);
                web.Dispose();
                done(result);
            };
        }

        // 실패 이유는 서버 상태 코드로 구분한다
        static DialogueResult ToResult(UnityWebRequest web)
        {
            switch (web.result)
            {
                case UnityWebRequest.Result.Success:
                    return ParseLine(web.downloadHandler.text);

                case UnityWebRequest.Result.ProtocolError:
                    string reason = web.responseCode switch
                    {
                        429 => "한도 초과(429)",
                        401 or 403 => "키 문제",
                        _ => "서버 오류",
                    };
                    return DialogueResult.Fail($"{reason} {web.responseCode}: {web.downloadHandler?.text}");

                default:
                    return DialogueResult.Fail($"연결 실패 · 시간 초과: {web.error}");
            }
        }

        // 빈 대사(금칙어 등)는 실패로 보고 말풍선을 띄우지 않는다
        static DialogueResult ParseLine(string json)
        {
            try
            {
                string line = JsonUtility.FromJson<DialogueLine>(json)?.line;
                if (string.IsNullOrWhiteSpace(line))
                    return DialogueResult.Fail("형식 오류: 빈 대사");
                return DialogueResult.Ok(line.Trim());
            }
            catch (ArgumentException e)
            {
                return DialogueResult.Fail("형식 오류: " + e.Message);
            }
        }
    }
}
