using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    public readonly struct SafeAreaMargins
    {
        public readonly float Left;
        public readonly float Right;
        public readonly float Top;
        public readonly float Bottom;

        public SafeAreaMargins(float left, float right, float top, float bottom)
        {
            Left = left;
            Right = right;
            Top = top;
            Bottom = bottom;
        }
    }

    public static class SafeAreaHelper
    {
        public static SafeAreaMargins ComputeMargins(Rect safeArea, float screenWidth, float screenHeight, float basePad = 10f)
        {
            if (screenWidth <= 0f || screenHeight <= 0f)
            {
                return new SafeAreaMargins(basePad, basePad, basePad, basePad);
            }

            float left = Mathf.Max(0f, safeArea.xMin) + basePad;
            float right = Mathf.Max(0f, screenWidth - safeArea.xMax) + basePad;
            // Screen.safeArea uses bottom-left origin; UI Toolkit paddingTop is from top.
            float bottom = Mathf.Max(0f, safeArea.yMin) + basePad;
            float top = Mathf.Max(0f, screenHeight - safeArea.yMax) + basePad;

            return new SafeAreaMargins(left, right, top, bottom);
        }

        public static void ApplyTo(VisualElement element, float basePad = 10f)
        {
            if (element == null) return;
            SafeAreaMargins m = ComputeMargins(Screen.safeArea, Screen.width, Screen.height, basePad);
            element.style.paddingLeft = m.Left;
            element.style.paddingRight = m.Right;
            element.style.paddingTop = m.Top;
            element.style.paddingBottom = m.Bottom;
        }
    }
}
