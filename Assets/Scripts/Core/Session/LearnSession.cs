using System;
using System.Collections.Generic;

namespace RubiksCubeTrainer.Core
{
    public readonly struct HintInfo
    {
        public readonly bool HasHint;
        public readonly bool IsRecovery;
        public readonly MoveToken TargetMove;
        public readonly string Message;
        public readonly bool[] LayerHighlightMask;

        public HintInfo(bool hasHint, bool isRecovery, MoveToken targetMove, string message, bool[] layerHighlightMask)
        {
            HasHint = hasHint;
            IsRecovery = isRecovery;
            TargetMove = targetMove;
            Message = message;
            LayerHighlightMask = layerHighlightMask;
        }
    }

    /// <summary>
    /// Guided Learn mode session:
    /// - Tracks expected step index and bounded off-path stack (cap 100)
    /// - Wrong moves stay applied; manual inverse move pops off-path stack automatically
    /// - Undo pops off-path first, then rewinds expected steps
    /// - Goal predicate wins immediately even from an alternate/off-path route
    /// - usedHint is sticky for the attempt until ResetCase
    /// </summary>
    public sealed class LearnSession
    {
        public const int MaxOffPathDepth = 100;

        private readonly List<MoveToken> _solution = new List<MoveToken>();
        private readonly Stack<MoveToken> _offPathMoves = new Stack<MoveToken>();
        private CubeState _setupState = CubeState.CreateSolved();

        public AlgorithmEntryDto ActiveEntry { get; private set; }
        public int ExpectedIndex { get; private set; }
        public int TotalSteps => _solution.Count;
        public int OffPathCount => _offPathMoves.Count;
        public bool OffPathOverflowed { get; private set; }
        public bool IsOffPath => (_offPathMoves.Count > 0 || OffPathOverflowed) && !IsCompleted;
        public bool UsedHint { get; private set; }
        public bool HighlightEnabled { get; set; } = true;
        public bool HasStartedTimer { get; private set; }
        public bool IsCompleted { get; private set; }
        public int MoveCount { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public long ElapsedMs => Math.Max(0L, (long)Math.Round(ElapsedSeconds * 1000.0));
        public HintInfo? ActiveHint { get; private set; }
        public IReadOnlyList<MoveToken> SolutionTokens => _solution;

        public event Action<PracticeRecordDto> OnAttemptCompleted;

        public CubeState LoadCase(AlgorithmEntryDto entry, bool defaultHighlight)
        {
            ActiveEntry = entry ?? throw new ArgumentNullException(nameof(entry));
            HighlightEnabled = defaultHighlight;

            _solution.Clear();
            List<MoveToken> parsed = MoveNotationParser.ParseSequence(entry.solutionMoves);
            _solution.AddRange(parsed);

            _setupState = CubeState.CreateSolved();
            if (!string.IsNullOrWhiteSpace(entry.setupMoves))
            {
                _setupState.ApplySequence(entry.setupMoves);
            }
            else
            {
                _setupState.ApplySequence(MoveNotationParser.InvertSequence(_solution));
            }

            return ResetAttemptInternal();
        }

        public CubeState ResetCase()
        {
            if (ActiveEntry == null)
            {
                return CubeState.CreateSolved();
            }
            return ResetAttemptInternal();
        }

        private CubeState ResetAttemptInternal()
        {
            _offPathMoves.Clear();
            OffPathOverflowed = false;
            ExpectedIndex = 0;
            UsedHint = false;
            HasStartedTimer = false;
            IsCompleted = false;
            MoveCount = 0;
            ElapsedSeconds = 0.0;
            ActiveHint = null;
            return _setupState.Clone();
        }

        public void Tick(double deltaSeconds)
        {
            if (!HasStartedTimer || IsCompleted)
            {
                return;
            }
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds <= 0.0)
            {
                return;
            }
            ElapsedSeconds += deltaSeconds;
        }

        public void NotifyUserMove(MoveToken move, CubeState stateAfterMove)
        {
            if (ActiveEntry == null || IsCompleted || stateAfterMove == null)
            {
                return;
            }

            if (!HasStartedTimer)
            {
                HasStartedTimer = true;
            }
            MoveCount++;

            if (_offPathMoves.Count > 0)
            {
                // Seamless manual recovery: playing the inverse of the last wrong move pops off-path.
                if (move == _offPathMoves.Peek().Inverse())
                {
                    _offPathMoves.Pop();
                }
                else if (_offPathMoves.Count < MaxOffPathDepth)
                {
                    _offPathMoves.Push(move);
                }
                else
                {
                    // Bounded stack invariant: mark overflow explicitly so UI/hint guides user to Reset Case
                    // instead of silently dropping the oldest move and soft-locking completion.
                    OffPathOverflowed = true;
                    TrimBottomAndPush(move);
                }
            }
            else if (ExpectedIndex < _solution.Count && move == _solution[ExpectedIndex])
            {
                ExpectedIndex++;
            }
            else
            {
                _offPathMoves.Push(move);
            }

            // Goal check wins immediately even if reached via an alternate/off-path sequence.
            if (GoalPredicates.Evaluate(ActiveEntry.goalType, stateAfterMove))
            {
                IsCompleted = true;
                _offPathMoves.Clear();
                OffPathOverflowed = false;
                ActiveHint = null;
                var record = new PracticeRecordDto
                {
                    mode = "learn",
                    caseId = ActiveEntry.id,
                    elapsedMs = ElapsedMs,
                    moveCount = MoveCount,
                    usedHint = UsedHint,
                    timestampUtc = DateTime.UtcNow.ToString("O")
                };
                OnAttemptCompleted?.Invoke(record);
                return;
            }

            // Keep any active hint synchronized immediately after every move.
            if (ActiveHint.HasValue)
            {
                ActiveHint = ComputeNextHint();
            }
        }

        public HintInfo RevealNextStep()
        {
            if (ActiveEntry == null || IsCompleted)
            {
                ActiveHint = default;
                return default;
            }

            UsedHint = true;
            HintInfo hint = ComputeNextHint();
            ActiveHint = hint;
            return hint;
        }

        public bool TryUndoLast(out MoveToken inverseMoveToApply)
        {
            inverseMoveToApply = default;
            if (ActiveEntry == null || IsCompleted)
            {
                return false;
            }

            if (_offPathMoves.Count > 0)
            {
                MoveToken wrong = _offPathMoves.Pop();
                inverseMoveToApply = wrong.Inverse();
            }
            else if (ExpectedIndex > 0)
            {
                ExpectedIndex--;
                inverseMoveToApply = _solution[ExpectedIndex].Inverse();
            }
            else
            {
                return false;
            }

            // Note: UsedHint stays latched until ResetCase.
            if (ActiveHint.HasValue)
            {
                ActiveHint = ComputeNextHint();
            }
            return true;
        }

        private HintInfo ComputeNextHint()
        {
            if (OffPathOverflowed)
            {
                return new HintInfo(
                    hasHint: true,
                    isRecovery: true,
                    targetMove: default,
                    message: "Off-path limit reached (100 moves) — press Reset Case to restart cleanly.",
                    layerHighlightMask: null);
            }

            if (_offPathMoves.Count > 0)
            {
                MoveToken recovery = _offPathMoves.Peek().Inverse();
                return new HintInfo(
                    hasHint: true,
                    isRecovery: true,
                    targetMove: recovery,
                    message: $"Off path — turn {recovery.ToNotation()} (or press Undo Last) to recover.",
                    layerHighlightMask: HighlightMasks.BuildForMoveLayer(recovery));
            }

            if (ExpectedIndex < _solution.Count)
            {
                MoveToken next = _solution[ExpectedIndex];
                return new HintInfo(
                    hasHint: true,
                    isRecovery: false,
                    targetMove: next,
                    message: $"Step {ExpectedIndex + 1}/{_solution.Count}: turn {next.ToNotation()}",
                    layerHighlightMask: HighlightMasks.BuildForMoveLayer(next));
            }

            return default;
        }

        private void TrimBottomAndPush(MoveToken move)
        {
            MoveToken[] arr = _offPathMoves.ToArray(); // top is index 0
            _offPathMoves.Clear();
            // Rebuild keeping newest MaxOffPathDepth - 1 items.
            for (int i = Math.Min(arr.Length - 1, MaxOffPathDepth - 2); i >= 0; i--)
            {
                _offPathMoves.Push(arr[i]);
            }
            _offPathMoves.Push(move);
        }
    }
}
