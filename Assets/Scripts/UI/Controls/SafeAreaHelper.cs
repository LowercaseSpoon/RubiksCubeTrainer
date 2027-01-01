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
        public static SafeAreaMargins ComputeMargins(
            Rect safeArea, float screenWidth, float screenHeight, float basePad = 10f)
        {
            return ComputeMargins(safeArea, screenWidth, screenHeight, screenWidth, screenHeight, basePad);
        }

        /// <summary>
        /// Converts physical Screen.safeArea pixel insets into UI Toolkit panel layout units
        /// (accounting for PanelSettings ScaleWithScreenSize on 2x/3x Retina mobile displays).
        /// </summary>
        public static SafeAreaMargins ComputeMargins(
            Rect safeArea,
            float screenWidth,
            float screenHeight,
            float panelWidth,
            float panelHeight,
            float basePad = 10f)
        {
            if (screenWidth <= 0f || screenHeight <= 0f || panelWidth <= 0f || panelHeight <= 0f)
            {
                return new SafeAreaMargins(basePad, basePad, basePad, basePad);
            }

            float scaleX = panelWidth / screenWidth;
            float scaleY = panelHeight / screenHeight;

            float left = Mathf.Max(0f, safeArea.xMin) * scaleX + basePad;
            float right = Mathf.Max(0f, screenWidth - safeArea.xMax) * scaleX + basePad;
            // Screen.safeArea uses bottom-left origin; UI Toolkit paddingTop is from top.
            float bottom = Mathf.Max(0f, safeArea.yMin) * scaleY + basePad;
            float top = Mathf.Max(0f, screenHeight - safeArea.yMax) * scaleY + basePad;

            return new SafeAreaMargins(left, right, top, bottom);
        }

        public static void ApplyTo(VisualElement element, float basePad = 10f)
        {
            if (element == null) return;
            IPanel panel = element.panel;
            float panelW = Screen.width;
            float panelH = Screen.height;
            if (panel != null && panel.visualTree != null &&
                panel.visualTree.layout.width > 0f && panel.visualTree.layout.height > 0f)
            {
                panelW = panel.visualTree.layout.width;
                panelH = panel.visualTree.layout.height;
            }

            SafeAreaMargins m = ComputeMargins(Screen.safeArea, Screen.width, Screen.height, panelW, panelH, basePad);
            element.style.paddingLeft = m.Left;
            element.style.paddingRight = m.Right;
            element.style.paddingTop = m.Top;
            element.style.paddingBottom = m.Bottom;
        }
    }
}
