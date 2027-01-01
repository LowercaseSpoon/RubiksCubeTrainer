using RubiksCubeTrainer.Core;
using UnityEngine;

namespace RubiksCubeTrainer.Runtime
{
    /// <summary>
    /// Explicit asset references for all URP cube materials (SRP Batcher safe,
    /// zero runtime Shader.Find calls, zero MaterialPropertyBlock usage).
    /// </summary>
    [CreateAssetMenu(fileName = "CubeVisualConfig", menuName = "RubiksCubeTrainer/Cube Visual Config")]
    public sealed class CubeVisualConfig : ScriptableObject
    {
        public Material BodyMaterial;
        public Material ArrowMaterial;

        [Header("Lit Sticker Materials (order: Yellow, White, Green, Blue, Orange, Red)")]
        public Material[] LitStickers = new Material[6];

        [Header("Dim Sticker Materials (order: Yellow, White, Green, Blue, Orange, Red)")]
        public Material[] DimStickers = new Material[6];

        [Header("Focus Sticker Materials (order: Yellow, White, Green, Blue, Orange, Red)")]
        public Material[] FocusStickers = new Material[6];

        [Header("Animation & Geometry")]
        public float CubieSpacing = 1.0f;
        public float CubieBodySize = 0.94f;
        public float StickerSize = 0.82f;
        public float StickerFocusSize = 0.86f;
        public float StickerOffset = 0.476f;
        public float StickerFocusOffset = 0.484f;
        public float QuarterTurnDuration = 0.16f;
        public float DoubleTurnDuration = 0.24f;

        public Material GetStickerMaterial(FaceColor color, int variant)
        {
            int idx = (int)color;
            Material[] arr = variant == 2 ? FocusStickers : (variant == 1 ? DimStickers : LitStickers);
            if (arr == null || idx < 0 || idx >= arr.Length || arr[idx] == null)
            {
                return BodyMaterial;
            }
            return arr[idx];
        }
    }
}
