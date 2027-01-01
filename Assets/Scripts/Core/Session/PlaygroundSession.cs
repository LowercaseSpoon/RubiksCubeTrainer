using System;
using System.Collections.Generic;

namespace RubiksCubeTrainer.Core
{
    public enum PlaygroundState
    {
        Idle = 0,
        Scrambled = 1,
        Running = 2,
        Solved = 3
    }

    /// <summary>
    /// Deterministic Playground session &amp; timer state machine (zero System.Threading).
    /// Timer starts ONLY on the first user-initiated layer turn after a scramble and
    /// stops automatically when the cube returns to a center-relative solved state.
    /// </summary>
    public sealed class PlaygroundSession
    {
        public PlaygroundState Status { get; private set; } = PlaygroundState.Idle;
        public string CurrentScrambleNotation { get; private set; } = string.Empty;
        public double ElapsedSeconds { get; private set; }
        public long ElapsedMs => Math.Max(0L, (long)Math.Round(ElapsedSeconds * 1000.0));
        public int MoveCount { get; private set; }

        public event Action<PracticeRecordDto> OnSolveCompleted;

        public CubeState StartNewScramble(int length = ScrambleGenerator.DefaultLength, Random rng = null)
        {
            List<MoveToken> scramble = ScrambleGenerator.Generate(length, rng);
            CurrentScrambleNotation = MoveNotationParser.FormatSequence(scramble);
            ElapsedSeconds = 0.0;
            MoveCount = 0;
            Status = PlaygroundState.Scrambled;

            CubeState cube = CubeState.CreateSolved();
            cube.ApplySequence(scramble);
            return cube;
        }

        public CubeState ResetToSolved()
        {
            CurrentScrambleNotation = string.Empty;
            ElapsedSeconds = 0.0;
            MoveCount = 0;
            Status = PlaygroundState.Idle;
            return CubeState.CreateSolved();
        }

        public void Tick(double deltaSeconds)
        {
            if (Status != PlaygroundState.Running)
            {
                return;
            }
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds <= 0.0)
            {
                return;
            }
            ElapsedSeconds += deltaSeconds;
        }

        /// <summary>
        /// Call when a user-initiated move is applied to the Playground cube.
        /// Camera movement must never invoke this method.
        /// </summary>
        public void NotifyUserMove(CubeState stateAfterMove)
        {
            if (stateAfterMove == null)
            {
                return;
            }

            if (Status == PlaygroundState.Scrambled)
            {
                Status = PlaygroundState.Running;
                MoveCount = 1;
            }
            else if (Status == PlaygroundState.Running)
            {
                MoveCount++;
            }
            else
            {
                // Free turns in Idle or after Solved do not start/re-save a solve.
                return;
            }

            if (stateAfterMove.IsCubeSolved())
            {
                Status = PlaygroundState.Solved;
                var record = new PracticeRecordDto
                {
                    mode = "playground",
                    caseId = "scramble",
                    elapsedMs = ElapsedMs,
                    moveCount = MoveCount,
                    usedHint = false,
                    timestampUtc = DateTime.UtcNow.ToString("O")
                };
                OnSolveCompleted?.Invoke(record);
            }
        }

        public static string FormatElapsed(long elapsedMs)
        {
            if (elapsedMs < 0) elapsedMs = 0;
            long totalCentis = elapsedMs / 10;
            long centis = totalCentis % 100;
            long totalSeconds = totalCentis / 100;
            long seconds = totalSeconds % 60;
            long minutes = totalSeconds / 60;
            return $"{minutes:D2}:{seconds:D2}.{centis:D2}";
        }
    }
}
