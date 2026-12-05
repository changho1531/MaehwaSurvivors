using Game.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    // 조기 소환 가능 시각부터 보이고 보스 단계가 되면 숨는다. 버튼이 생기는 것 자체가 알림이다.
    public class BossSummonButton : MonoBehaviour
    {
        [SerializeField] WaveDirector waves;
        [SerializeField] Button button;

        public Button Button => button;
        public bool IsVisible => button != null && button.gameObject.activeSelf;

        void Awake()
        {
            button.onClick.AddListener(OnClick);
            button.gameObject.SetActive(false);
        }

        void Update()
        {
            bool visible = waves != null && waves.CanSummonEarly;
            if (button.gameObject.activeSelf != visible)
                button.gameObject.SetActive(visible);
        }

        void OnClick()
        {
            if (waves != null)
                waves.SummonBossEarly();
        }
    }
}
