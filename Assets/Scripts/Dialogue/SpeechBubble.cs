using Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Dialogue
{
    /// <summary>
    /// [흐름 ⑥] 주인공 머리 위 말풍선. 주인공의 자식에 월드 공간 캔버스를 코드로 만들어 붙이므로 따로 따라갈 필요가 없다 —
    /// 계속 움직이는 게임이라 말풍선이 제자리에 남으면 누가 한 말인지 놓친다.
    /// 남은 시간 · 사라짐은 게임 시간이라 일시정지 · 카드 화면 중에는 멈춘다. 등장 팝만 실시간(멈춘 화면에서 응답이 와도 모양은 잡히게).
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        [Tooltip("※ 주인공 발 위치에서 말풍선 꼬리 끝까지")]
        [SerializeField] Vector2 offset = new(0f, 1.3f);
        [Tooltip("※ 이 너비(캔버스 단위)를 넘으면 줄바꿈")]
        [SerializeField, Min(50f)] float maxWidth = 420f;
        [SerializeField, Min(8)] int fontSize = 30;
        [SerializeField] Color background = new(0f, 0f, 0f, 0.72f);
        [SerializeField, Min(0f)] float popSeconds = 0.15f;
        [SerializeField, Min(0f)] float fadeSeconds = 0.3f;
        [SerializeField] Font font;

        const float CanvasScale = 0.01f; // 캔버스 100단위 = 월드 1칸
        const float Padding = 14f;

        CanvasGroup group;
        RectTransform box;
        RectTransform textRect;
        Text text;
        float remaining;
        float popElapsed;

        public bool IsShowing => group != null && group.gameObject.activeSelf;
        public string CurrentLine => text != null ? text.text : null;

        void Awake() => Build();

        /// <summary>새 대사가 오면 이전 말풍선을 바로 교체한다.</summary>
        public void Show(string line, float seconds)
        {
            Build();
            text.text = line;
            // 한 줄 너비로 재 보고, 최대 너비를 넘으면 그 너비에서 줄바꿈한 높이를 쓴다
            textRect.sizeDelta = new Vector2(maxWidth, 0f);
            float width = Mathf.Min(text.preferredWidth, maxWidth);
            textRect.sizeDelta = new Vector2(width, 0f);
            textRect.sizeDelta = new Vector2(width, text.preferredHeight);
            box.sizeDelta = textRect.sizeDelta + Vector2.one * Padding * 2f;

            remaining = seconds;
            popElapsed = 0f;
            group.alpha = 1f;
            group.gameObject.SetActive(true);
            group.transform.localScale = Vector3.one * CanvasScale * 0.8f;
        }

        public void Hide()
        {
            if (group != null)
                group.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsShowing)
                return;
            // 등장 팝: 0.8배 → 1배 (실시간 — 멈춘 화면에서 응답이 와도 모양은 잡히게)
            popElapsed += Time.unscaledDeltaTime;
            float pop = popSeconds > 0f ? Mathf.Clamp01(popElapsed / popSeconds) : 1f;
            float easeOut = 1f - (1f - pop) * (1f - pop); // 처음엔 빠르게, 끝에서 부드럽게
            group.transform.localScale = Vector3.one * (CanvasScale * Mathf.Lerp(0.8f, 1f, easeOut));

            // 남은 시간 · 사라짐 (게임 시간): 마지막 fadeSeconds 동안 투명해진다
            remaining -= Time.deltaTime;
            group.alpha = fadeSeconds > 0f ? Mathf.Clamp01(remaining / fadeSeconds) : 1f;
            if (remaining <= 0f)
                Hide();
        }

        // 말풍선 UI(캔버스 → 상자 → 꼬리 · 글자)를 코드로 한 번만 만든다. 프리팹 없이 주인공에 붙이기만 하면 동작
        void Build()
        {
            if (group != null)
                return;
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var root = new GameObject("BubbleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            root.transform.localPosition = offset;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 500; // 적 · 이펙트 위
            group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            box = CreateImage("Box", root.transform, background);
            box.pivot = new Vector2(0.5f, 0f); // 아래 가운데 = 꼬리 쪽이 주인공 머리
            var tail = CreateImage("Tail", box, background);
            tail.anchorMin = tail.anchorMax = new Vector2(0.5f, 0f);
            tail.sizeDelta = new Vector2(18f, 18f);
            tail.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(box, false);
            text = textGo.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            textRect = (RectTransform)textGo.transform;

            root.SetActive(false);
        }

        static RectTransform CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = UiSprites.Solid;
            image.color = color;
            image.raycastTarget = false;
            return (RectTransform)go.transform;
        }
    }
}
