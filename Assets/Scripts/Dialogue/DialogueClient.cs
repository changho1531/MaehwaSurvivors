using System;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Game.Dialogue
{
    /// <summary>
    /// [흐름 ④] 로컬 대사 서버(Spring Boot)에 HTTP POST.
    /// UnityWebRequest는 비동기라 응답을 기다리는 동안에도 게임이 멈추지 않고, 완료 콜백은 메인 스레드에서 온다.
    /// 이 클래스는 "보내고 결과를 성공/실패로 돌려주기"만 한다. 화면 처리는 DialogueDirector 담당 (책임 분리).
    /// IDialogueClient 인터페이스 뒤에 있어서 테스트는 가짜 클라이언트로 바꿔 서버 없이 돌린다.
    /// </summary>
    public class DialogueClient : IDialogueClient
    {
        readonly string url;
        readonly int timeoutSeconds;

        public DialogueClient(string url, float timeoutSeconds)
        {
            this.url = url;
            // UnityWebRequest.timeout은 정수 초라 올림. 늦게 온 대사는 상황이 지나간 뒤라 어색하므로 버린다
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

        // 응답 → 성공(대사) / 실패(이유). 실패 이유는 서버의 상태 코드로 구분한다 (서버 DialogueController와 짝)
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
                    // 연결 실패(서버 꺼짐)와 시간 초과(3초)가 여기로 온다. error 문자열로 구분된다
                    return DialogueResult.Fail($"연결 실패 · 시간 초과: {web.error}");
            }
        }

        // {"line": "..."} → 대사. 빈 대사(SafeGuard 금칙어 등)는 실패로 보고 말풍선을 띄우지 않는다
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
