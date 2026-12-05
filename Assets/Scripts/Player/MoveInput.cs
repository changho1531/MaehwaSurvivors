using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    public static class MoveInput
    {
        public static Vector2 Read(Keyboard keyboard)
        {
            if (keyboard == null)
                return Vector2.zero;

            float x = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                           keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
            float y = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                           keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);

            // 대각선이 더 빨라지지 않게
            var move = new Vector2(x, y);
            return move.sqrMagnitude > 1f ? move.normalized : move;
        }

        static float Axis(bool positive, bool negative)
        {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }
    }
}
