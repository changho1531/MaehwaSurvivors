using Game.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    // 초가 바뀔 때만 다시 쓴다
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
