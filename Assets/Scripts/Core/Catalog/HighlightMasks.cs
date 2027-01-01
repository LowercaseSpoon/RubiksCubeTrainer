using System;

namespace RubiksCubeTrainer.Core
{
    /// <summary>
    /// Computes 54-sticker focus masks for Learn mode highlighting and next-step layer cues.
    /// </summary>
    public static class HighlightMasks
    {
        public static bool[] Build(string mode)
        {
            var mask = new bool[CubeState.FaceletCount];
            if (string.IsNullOrEmpty(mode) || mode == "none")
            {
                return null;
            }

            for (int i = 0; i < CubeState.FaceletCount; i++)
            {
                FaceletKey k = CubeState.Keys[i];
                Int3 p = k.Position;
                Int3 n = k.Normal;

                switch (mode)
                {
                    case "whiteCross":
                        mask[i] = p.Y == -1 && (p.X == 0 || p.Z == 0);
                        break;
                    case "whiteCorners":
                        mask[i] = p.Y == -1;
                        break;
                    case "secondLayer":
                        mask[i] = p.Y <= 0;
                        break;
                    case "f2lFR":
                        mask[i] = (p.X == 1 && p.Z == -1 && p.Y <= 0) || (p.Y == -1 && (p.X == 0 || p.Z == 0));
                        break;
                    case "yellowCross":
                        mask[i] = p.Y == 1 && n == Int3.Up && (p.X == 0 || p.Z == 0);
                        break;
                    case "yellowEdges":
                        mask[i] = p.Y == 1 && (p.X == 0 || p.Z == 0);
                        break;
                    case "yellowCorners":
                        mask[i] = p.Y == 1 && Math.Abs(p.X) == 1 && Math.Abs(p.Z) == 1;
                        break;
                    case "topFace":
                        mask[i] = n == Int3.Up;
                        break;
                    case "topLayer":
                        mask[i] = p.Y == 1;
                        break;
                    case "fullCube":
                        mask[i] = true;
                        break;
                    default:
                        mask[i] = p.Y == 1;
                        break;
                }
            }

            return mask;
        }

        public static bool[] BuildForMoveLayer(MoveToken move)
        {
            MoveSpec spec = MoveDefinitions.GetSpec(move.Base);
            var mask = new bool[CubeState.FaceletCount];
            for (int i = 0; i < CubeState.FaceletCount; i++)
            {
                mask[i] = spec.AffectsCubie(CubeState.Keys[i].Position);
            }
            return mask;
        }
    }
}
