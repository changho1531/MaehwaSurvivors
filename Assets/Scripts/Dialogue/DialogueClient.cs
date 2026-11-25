using System;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Game.Dialogue
{
    /// <summary>
    /// 로컬 대사 서버에 POST (13절). UnityWebRequest는 비동기라 게임이 멈추지 않고, 완료 콜백은 메인 스레드에서 온다.
    /// 실패 이유를 문자열로 돌려줄 뿐 화면 처리는 하지 않는다 (규칙 7은 DialogueDirector 담당).
    /// </summary>
    public class DialogueClient : IDialogueClient
    {
        readonly string url;
        readonly int timeoutSeconds;

        public DialogueClient(string url, float timeoutSeconds)
        {
            this.url = url;
            this.timeoutSeconds = Mathf.Max(1, Mathf.CeilToInt(timeoutSeconds));
        }

        public void Send(DialogueRequest request, Action<DialogueResult> done)
        {
            var web = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(request))),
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

        static DialogueResult ToResult(UnityWebRequest web)
        {
            switch (web.result)
            {
                case UnityWebRequest.Result.Success:
                    try
                    {
                        var line = JsonUtility.FromJson<DialogueLine>(web.downloadHandler.text)?.line;
                        return string.IsNullOrWhiteSpace(line) ? DialogueResult.Fail("형식 오류: 빈 대사") : DialogueResult.Ok(line.Trim());
                    }
                    catch (ArgumentException e)
                    {
                        return DialogueResult.Fail("형식 오류: " + e.Message);
                    }
                case UnityWebRequest.Result.ProtocolError:
                    string reason = web.responseCode switch
                    {
                        429 => "한도 초과(429)",
                        401 or 403 => "키 문제",
                        _ => "서버 오류",
                    };
                    return DialogueResult.Fail($"{reason} {web.responseCode}: {web.downloadHandler?.text}");
                default:
                    // 연결 실패와 시간 초과가 여기로 온다 (error 문자열로 구분됨: "Cannot connect" / "Request timeout")
                    return DialogueResult.Fail($"연결 실패 · 시간 초과: {web.error}");
            }
        }
    }
}
