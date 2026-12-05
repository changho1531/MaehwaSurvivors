using Game.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>HUD 우측 상단 생존 시간 mm:ss.</summary>
    public class SurvivalTimeView : MonoBehaviour
    {
        [SerializeField] RunStats stats;
        [SerializeField] Text text;

        int shownSecond = -1;

        public Text Text => text;

        void Update()
        {
            int second = Mathf.FloorToInt(stats.Elapsed);
            if (second == shownSecond)
                return;
            shownSecond = second;
            text.text = RunStats.Format(stats.Elapsed);
        }
    }
}
