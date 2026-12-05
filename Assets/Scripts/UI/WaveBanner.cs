using Game.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>웨이브 전환 문구 ("제 N파"). 상단 중앙에 잠깐 띄우고, 게임은 멈추지 않는다.</summary>
    public class WaveBanner : MonoBehaviour
    {
        [SerializeField] WaveDirector waves;
        [SerializeField] Text text;
        [Tooltip("※ {0} = 웨이브 번호")]
        [SerializeField] string format = "제 {0}파";
        [SerializeField, Min(0f)] float fadeSeconds = 0.5f;

        float remaining;

        public bool IsShowing => text != null && text.enabled;
        public string Label => text != null ? text.text : "";

        void Awake()
        {
            if (text != null)
                text.enabled = false;
        }

        void OnEnable()
        {
            if (waves != null)
                waves.WaveChanged += Show;
        }

        void OnDisable()
        {
            if (waves != null)
                waves.WaveChanged -= Show;
        }

        void Show(int wave) => ShowText(string.Format(format, wave), waves.Table != null ? waves.Table.bannerSeconds : 2f);

        /// <summary>보스 등장 문구도 같은 자리</summary>
        public void ShowText(string message, float seconds)
        {
            remaining = seconds;
            text.text = message;
            text.enabled = true;
            SetAlpha(1f);
            UiTween.PopIn(text.transform, 1.5f, 0.35f, unscaled: false);
        }

        void Update()
        {
            if (!IsShowing)
                return;
            remaining -= Time.deltaTime;
            if (remaining <= 0f)
            {
                text.enabled = false;
                return;
            }
            SetAlpha(fadeSeconds > 0f ? Mathf.Clamp01(remaining / fadeSeconds) : 1f);
        }

        void SetAlpha(float alpha)
        {
            var c = text.color;
            c.a = alpha;
            text.color = c;
        }
    }
}
