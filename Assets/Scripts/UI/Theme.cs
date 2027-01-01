using UnityEngine;
using UnityEngine.UIElements;

namespace RubiksCubeTrainer.UI
{
    /// <summary>
    /// Centralized design tokens for the pure C# UI Toolkit tree builder.
    /// Zero .uxml / .uss files means zero GUID/query mismatches in batchmode.
    /// </summary>
    public static class Theme
    {
        public static readonly Color SurfaceDark = new Color(0.08f, 0.09f, 0.12f, 0.92f);
        public static readonly Color SurfaceCard = new Color(0.13f, 0.15f, 0.20f, 0.94f);
        public static readonly Color SurfaceButton = new Color(0.19f, 0.22f, 0.29f, 0.96f);
        public static readonly Color SurfaceButtonAccent = new Color(0.16f, 0.49f, 0.96f, 1f);
        public static readonly Color SurfaceButtonDanger = new Color(0.76f, 0.22f, 0.24f, 1f);
        public static readonly Color SurfaceButtonHighlight = new Color(0.95f, 0.68f, 0.12f, 1f);
        public static readonly Color SurfaceButtonSuccess = new Color(0.16f, 0.65f, 0.39f, 1f);
        public static readonly Color SurfaceBannerWarn = new Color(0.62f, 0.36f, 0.06f, 0.95f);

        public static readonly Color TextPrimary = new Color(0.95f, 0.96f, 0.98f, 1f);
        public static readonly Color TextSecondary = new Color(0.70f, 0.74f, 0.82f, 1f);
        public static readonly Color TextDark = new Color(0.07f, 0.08f, 0.10f, 1f);

        public static readonly Color BorderSubtle = new Color(1f, 1f, 1f, 0.10f);

        public const float RadiusSm = 8f;
        public const float RadiusMd = 12f;
        public const float MinTouchHeight = 44f;

        public static void ApplyCard(VisualElement el)
        {
            el.style.backgroundColor = SurfaceCard;
            el.style.borderTopLeftRadius = RadiusMd;
            el.style.borderTopRightRadius = RadiusMd;
            el.style.borderBottomLeftRadius = RadiusMd;
            el.style.borderBottomRightRadius = RadiusMd;
            el.style.borderTopWidth = 1f;
            el.style.borderBottomWidth = 1f;
            el.style.borderLeftWidth = 1f;
            el.style.borderRightWidth = 1f;
            el.style.borderTopColor = BorderSubtle;
            el.style.borderBottomColor = BorderSubtle;
            el.style.borderLeftColor = BorderSubtle;
            el.style.borderRightColor = BorderSubtle;
            el.style.paddingLeft = 10f;
            el.style.paddingRight = 10f;
            el.style.paddingTop = 8f;
            el.style.paddingBottom = 8f;
        }

        public static Button CreateButton(string text, string elementName, Color bgColor, float minHeight = MinTouchHeight)
        {
            var btn = new Button { text = text, name = elementName };
            btn.style.backgroundColor = bgColor;
            btn.style.color = bgColor == SurfaceButtonHighlight ? TextDark : TextPrimary;
            btn.style.minHeight = minHeight;
            btn.style.unityFontStyleAndWeight = FontStyle.Bold;
            btn.style.fontSize = 14f;
            btn.style.borderTopLeftRadius = RadiusSm;
            btn.style.borderTopRightRadius = RadiusSm;
            btn.style.borderBottomLeftRadius = RadiusSm;
            btn.style.borderBottomRightRadius = RadiusSm;
            btn.style.borderTopWidth = 0f;
            btn.style.borderBottomWidth = 0f;
            btn.style.borderLeftWidth = 0f;
            btn.style.borderRightWidth = 0f;
            btn.style.marginLeft = 2f;
            btn.style.marginRight = 2f;
            btn.style.marginTop = 2f;
            btn.style.marginBottom = 2f;
            btn.style.paddingLeft = 8f;
            btn.style.paddingRight = 8f;
            return btn;
        }

        public static Label CreateLabel(string text, string elementName, float fontSize = 14f, bool bold = false, Color? color = null)
        {
            var lbl = new Label(text) { name = elementName };
            lbl.style.fontSize = fontSize;
            lbl.style.color = color ?? TextPrimary;
            if (bold)
            {
                lbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            }
            lbl.style.whiteSpace = WhiteSpace.Normal;
            return lbl;
        }
    }
}
