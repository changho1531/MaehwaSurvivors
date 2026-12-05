using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Game.Tests.PlayMode
{
    /// <summary>
    /// 가상 키보드 입력을 쓰는 InGame 테스트의 공통 베이스.
    /// InputTestFixture가 입력 상태를 바꿔 끼우면 UI 입력 모듈의 static 공유 액션이 사라진 상태를 참조해 예외를 낸다.
    /// 그래서 Setup·TearDown 직전에 UnassignActions()로 공유 액션을 폐기한다.
    /// </summary>
    public abstract class InGameInputFixture : InputTestFixture
    {
        public override void Setup()
        {
            DestroyUiInputModules();
            base.Setup();
        }

        public override void TearDown()
        {
            DestroyUiInputModules();
            base.TearDown();
        }

        static void DestroyUiInputModules()
        {
            foreach (var module in Object.FindObjectsByType<InputSystemUIInputModule>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                module.UnassignActions();
                Object.DestroyImmediate(module.gameObject);
            }
        }
    }
}
