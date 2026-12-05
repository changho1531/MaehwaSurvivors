using Game.Audio;
using UnityEngine;

namespace Game.Core
{
    /// <summary>씬 진입점: GameManager·AudioManager를 만드는 유일한 곳. 다른 코드는 Current로 읽기만 해서 씬 전환 중 매니저가 잘못 새로 생기지 않는다.</summary>
    [DefaultExecutionOrder(-1000)]
    public class GameBootstrap : MonoBehaviour
    {
        [Tooltip("소리 데이터. 비우면 사운드 없이 돈다 (사운드는 부가 기능)")]
        [SerializeField] SoundLibrary sounds;

        void Awake()
        {
            GameManager.EnsureCreated();
            AudioManager.EnsureCreated(sounds);
        }
    }
}
