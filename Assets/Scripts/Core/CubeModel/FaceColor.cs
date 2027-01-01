using System;

namespace RubiksCubeTrainer.Core
{
    public enum CubeFace
    {
        U = 0,
        D = 1,
        F = 2,
        B = 3,
        R = 4,
        L = 5
    }

    public enum FaceColor
    {
        Yellow = 0,
        White = 1,
        Green = 2,
        Blue = 3,
        Orange = 4,
        Red = 5
    }

    /// <summary>
    /// Single source of truth for the physically valid Western WCA color scheme:
    /// Yellow=U (+Y), White=D (-Y), Green=F (-Z), Blue=B (+Z), Orange=R (+X), Red=L (-X).
    /// Proof: rotating standard White=U / Green=F / Red=R / Orange=L by 180 deg around F-B
    /// yields Yellow=U / White=D / Green=F / Blue=B / Orange=R / Red=L.
    /// </summary>
    public static class CubeColorPalette
    {
        public static readonly CubeFace[] AllFaces =
        {
            CubeFace.U, CubeFace.D, CubeFace.F, CubeFace.B, CubeFace.R, CubeFace.L
        };

        public static readonly FaceColor[] AllColors =
        {
            FaceColor.Yellow, FaceColor.White, FaceColor.Green,
            FaceColor.Blue, FaceColor.Orange, FaceColor.Red
        };

        public static Int3 GetNormal(CubeFace face)
        {
            switch (face)
            {
                case CubeFace.U: return Int3.Up;
                case CubeFace.D: return Int3.Down;
                case CubeFace.F: return Int3.Front;
                case CubeFace.B: return Int3.Back;
                case CubeFace.R: return Int3.Right;
                case CubeFace.L: return Int3.Left;
                default: throw new ArgumentOutOfRangeException(nameof(face), face, null);
            }
        }

        public static CubeFace NormalToFace(Int3 normal)
        {
            if (normal == Int3.Up) return CubeFace.U;
            if (normal == Int3.Down) return CubeFace.D;
            if (normal == Int3.Front) return CubeFace.F;
            if (normal == Int3.Back) return CubeFace.B;
            if (normal == Int3.Right) return CubeFace.R;
            if (normal == Int3.Left) return CubeFace.L;
            throw new ArgumentException($"Not a unit face normal: {normal}", nameof(normal));
        }

        public static FaceColor GetSolvedColor(CubeFace face)
        {
            switch (face)
            {
                case CubeFace.U: return FaceColor.Yellow;
                case CubeFace.D: return FaceColor.White;
                case CubeFace.F: return FaceColor.Green;
                case CubeFace.B: return FaceColor.Blue;
                case CubeFace.R: return FaceColor.Orange;
                case CubeFace.L: return FaceColor.Red;
                default: throw new ArgumentOutOfRangeException(nameof(face), face, null);
            }
        }

        public static string GetColorName(FaceColor color)
        {
            switch (color)
            {
                case FaceColor.Yellow: return "Yellow";
                case FaceColor.White: return "White";
                case FaceColor.Green: return "Green";
                case FaceColor.Blue: return "Blue";
                case FaceColor.Orange: return "Orange";
                case FaceColor.Red: return "Red";
                default: throw new ArgumentOutOfRangeException(nameof(color), color, null);
            }
        }

        public static char GetFaceLetter(CubeFace face)
        {
            switch (face)
            {
                case CubeFace.U: return 'U';
                case CubeFace.D: return 'D';
                case CubeFace.F: return 'F';
                case CubeFace.B: return 'B';
                case CubeFace.R: return 'R';
                case CubeFace.L: return 'L';
                default: throw new ArgumentOutOfRangeException(nameof(face), face, null);
            }
        }
    }
}
