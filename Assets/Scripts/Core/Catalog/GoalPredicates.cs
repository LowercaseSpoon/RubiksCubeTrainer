using System;

namespace RubiksCubeTrainer.Core
{
    /// <summary>
    /// Center-relative stage-goal and layer-preservation predicates for all
    /// 7 Beginner LBL stages and CFOP (F2L, OLL, PLL).
    /// </summary>
    public static class GoalPredicates
    {
        public static readonly string[] BeginnerStageOrder =
        {
            "WhiteCross",
            "WhiteCorners",
            "SecondLayerEdges",
            "YellowCross",
            "AlignYellowEdges",
            "PositionYellowCorners",
            "OrientYellowCorners"
        };

        private static readonly Int3[] DEdges =
        {
            new Int3(0, -1, -1),
            new Int3(1, -1, 0),
            new Int3(0, -1, 1),
            new Int3(-1, -1, 0)
        };

        private static readonly Int3[] DCorners =
        {
            new Int3(1, -1, -1),
            new Int3(1, -1, 1),
            new Int3(-1, -1, 1),
            new Int3(-1, -1, -1)
        };

        private static readonly Int3[] EEdges =
        {
            new Int3(1, 0, -1),
            new Int3(1, 0, 1),
            new Int3(-1, 0, 1),
            new Int3(-1, 0, -1)
        };

        private static readonly Int3[] UEdges =
        {
            new Int3(0, 1, -1),
            new Int3(1, 1, 0),
            new Int3(0, 1, 1),
            new Int3(-1, 1, 0)
        };

        private static readonly Int3[] UCorners =
        {
            new Int3(1, 1, -1),
            new Int3(1, 1, 1),
            new Int3(-1, 1, 1),
            new Int3(-1, 1, -1)
        };

        public static bool Evaluate(string goalType, CubeState state)
        {
            if (state == null) return false;

            switch (goalType)
            {
                case "WhiteCross":
                case "Cross":
                    return IsCrossSolved(state);
                case "WhiteCorners":
                case "FirstLayer":
                    return IsFirstLayerSolved(state);
                case "SecondLayerEdges":
                case "SecondLayer":
                case "F2L":
                    return IsF2LSolved(state);
                case "YellowCross":
                case "TopCross":
                    return IsYellowCrossSolved(state);
                case "AlignYellowEdges":
                case "LLEdgesPermuted":
                    return IsYellowCrossEdgesAligned(state);
                case "PositionYellowCorners":
                case "LLCornersPermuted":
                    return IsLastLayerCornersPositioned(state);
                case "OrientYellowCorners":
                case "PLL":
                case "Solved":
                    return state.IsCubeSolved();
                case "OLL":
                    return IsOllSolved(state);
                default:
                    throw new ArgumentException($"Unknown goalType: '{goalType}'", nameof(goalType));
            }
        }

        public static bool IsCrossSolved(CubeState s)
        {
            for (int i = 0; i < DEdges.Length; i++)
            {
                if (!s.CubieColorsMatchHome(DEdges[i])) return false;
            }
            return true;
        }

        public static bool IsFirstLayerSolved(CubeState s)
        {
            if (!IsCrossSolved(s)) return false;
            for (int i = 0; i < DCorners.Length; i++)
            {
                if (!s.CubieColorsMatchHome(DCorners[i])) return false;
            }
            return true;
        }

        public static bool IsF2LSolved(CubeState s)
        {
            if (!IsFirstLayerSolved(s)) return false;
            for (int i = 0; i < EEdges.Length; i++)
            {
                if (!s.CubieColorsMatchHome(EEdges[i])) return false;
            }
            return true;
        }

        public static bool IsTopFaceOriented(CubeState s)
        {
            FaceColor uCenter = s.GetCenterColor(CubeFace.U);
            for (int i = 0; i < CubeState.FaceletCount; i++)
            {
                if (CubeState.Keys[i].Normal == Int3.Up && s.GetColor(i) != uCenter)
                {
                    return false;
                }
            }
            return true;
        }

        public static bool IsOllSolved(CubeState s)
        {
            return IsF2LSolved(s) && IsTopFaceOriented(s);
        }

        public static bool IsYellowCrossSolved(CubeState s)
        {
            if (!IsF2LSolved(s)) return false;
            FaceColor uCenter = s.GetCenterColor(CubeFace.U);
            for (int i = 0; i < UEdges.Length; i++)
            {
                if (s.GetColor(UEdges[i], Int3.Up) != uCenter)
                {
                    return false;
                }
            }
            return true;
        }

        public static bool IsYellowCrossEdgesAligned(CubeState s)
        {
            if (!IsYellowCrossSolved(s)) return false;
            for (int i = 0; i < UEdges.Length; i++)
            {
                if (!s.CubieColorsMatchHome(UEdges[i]))
                {
                    return false;
                }
            }
            return true;
        }

        public static bool IsLastLayerCornersPositioned(CubeState s)
        {
            if (!IsYellowCrossEdgesAligned(s)) return false;
            for (int i = 0; i < UCorners.Length; i++)
            {
                if (!s.CubieOccupiesHomeSlot(UCorners[i]))
                {
                    return false;
                }
            }
            return true;
        }

        public static bool IsF2LSlotSolved(CubeState s, Int3 cornerPos, Int3 edgePos)
        {
            return s.CubieColorsMatchHome(cornerPos) && s.CubieColorsMatchHome(edgePos);
        }
    }
}
