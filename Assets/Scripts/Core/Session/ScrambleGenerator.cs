using System;
using System.Collections.Generic;

namespace RubiksCubeTrainer.Core
{
    /// <summary>
    /// Generates non-trivial WCA-style scrambles using ONLY the 18 outer-layer moves.
    /// Avoids consecutive same-face moves (e.g. R R') and redundant opposite-axis
    /// triples (e.g. U D U), and guarantees the resulting state is never solved.
    /// </summary>
    public static class ScrambleGenerator
    {
        public const int DefaultLength = 20;

        private static readonly MoveBase[] OuterFaces =
        {
            MoveBase.U, MoveBase.D, MoveBase.R, MoveBase.L, MoveBase.F, MoveBase.B
        };

        public static List<MoveToken> Generate(int length = DefaultLength, Random rng = null)
        {
            if (length < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(length), "Scramble length must be >= 1.");
            }

            rng = rng ?? new Random();

            for (int attempt = 0; attempt < 16; attempt++)
            {
                var moves = new List<MoveToken>(length);
                MoveBase? prev1 = null;
                MoveBase? prev2 = null;

                for (int i = 0; i < length; i++)
                {
                    var candidates = new List<MoveBase>(OuterFaces.Length);
                    for (int f = 0; f < OuterFaces.Length; f++)
                    {
                        MoveBase face = OuterFaces[f];
                        if (prev1.HasValue && face == prev1.Value)
                        {
                            continue;
                        }
                        if (prev1.HasValue && prev2.HasValue &&
                            MoveDefinitions.IsSameAxis(face, prev1.Value) &&
                            MoveDefinitions.IsSameAxis(face, prev2.Value))
                        {
                            continue;
                        }
                        candidates.Add(face);
                    }

                    MoveBase chosen = candidates[rng.Next(candidates.Count)];
                    int quarterTurns = rng.Next(1, 4); // 1, 2, or 3
                    moves.Add(new MoveToken(chosen, quarterTurns));

                    prev2 = prev1;
                    prev1 = chosen;
                }

                CubeState check = CubeState.CreateSolved();
                check.ApplySequence(moves);
                if (!check.IsCubeSolved())
                {
                    return moves;
                }
            }

            throw new InvalidOperationException("Failed to generate a non-solved scramble.");
        }

        public static bool IsValidScramble(IReadOnlyList<MoveToken> moves, int minLength = DefaultLength)
        {
            if (moves == null || moves.Count < minLength)
            {
                return false;
            }

            for (int i = 0; i < moves.Count; i++)
            {
                if (MoveDefinitions.GetSpec(moves[i].Base).Kind != MoveKind.Outer)
                {
                    return false;
                }
                if (i >= 1 && moves[i].Base == moves[i - 1].Base)
                {
                    return false;
                }
                if (i >= 2 &&
                    MoveDefinitions.IsSameAxis(moves[i].Base, moves[i - 1].Base) &&
                    MoveDefinitions.IsSameAxis(moves[i].Base, moves[i - 2].Base))
                {
                    return false;
                }
            }

            CubeState state = CubeState.CreateSolved();
            state.ApplySequence(moves);
            return !state.IsCubeSolved();
        }
    }
}
