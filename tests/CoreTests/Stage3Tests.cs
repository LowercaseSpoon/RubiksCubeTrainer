using System;
using System.Collections.Generic;
using System.IO;
using RubiksCubeTrainer.Core;

namespace RubiksCubeTrainer.CoreTests
{
    internal static class Stage3Tests
    {
        public static void RegisterAll(Action<string, Action> run)
        {
            run("T-CORE-06: Beginner 7-stage LBL catalog math proof & highlight masks", TestBeginnerCatalog);
            run("T-CORE-07: LearnSession hint, off-path stack cap 100, manual inverse pop, Undo & goal wins", TestLearnSession);
            run("T-CORE-08: UrlAllowlistPolicy strict security & empty-default fail-closed", TestUrlAllowlist);
        }

        internal static string FindRepoRoot()
        {
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 8; i++)
            {
                if (Directory.Exists(Path.Combine(dir, "Assets", "Resources", "Algorithms")))
                {
                    return dir;
                }
                DirectoryInfo parent = Directory.GetParent(dir);
                if (parent == null) break;
                dir = parent.FullName;
            }
            throw new DirectoryNotFoundException("Could not locate Assets/Resources/Algorithms from " + AppContext.BaseDirectory);
        }

        private static void TestBeginnerCatalog()
        {
            string root = FindRepoRoot();
            string path = Path.Combine(root, "Assets", "Resources", "Algorithms", "beginner.json");
            string json = File.ReadAllText(path);

            var catalog = new AlgorithmCatalog();
            catalog.LoadSet(json, new SystemTextJsonAdapter());
            IReadOnlyList<AlgorithmEntryDto> entries = catalog.GetSet("beginner");
            TestAssert.True(entries.Count >= 7, "Beginner has >= 7 entries");

            var stagesPresent = new HashSet<string>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < entries.Count; i++)
            {
                AlgorithmEntryDto e = entries[i];
                TestAssert.True(ids.Add(e.id), $"Unique id: {e.id}");
                TestAssert.False(string.IsNullOrWhiteSpace(e.name), $"Non-empty name: {e.id}");
                TestAssert.False(string.IsNullOrWhiteSpace(e.description), $"Non-empty description: {e.id}");
                TestAssert.Equal(string.Empty, e.youtubeUrl, $"Empty unverified youtubeUrl in {e.id}");
                TestAssert.False(UrlAllowlistPolicy.Default.TryGetCanonicalUrl(e.youtubeUrl, out _), "Default allowlist rejects empty");

                List<MoveToken> setup = MoveNotationParser.ParseSequence(e.setupMoves);
                List<MoveToken> sol = MoveNotationParser.ParseSequence(e.solutionMoves);
                TestAssert.True(sol.Count > 0, $"Non-empty solution in {e.id}");

                CubeState state = CubeState.CreateSolved();
                state.ApplySequence(setup);
                TestAssert.False(GoalPredicates.Evaluate(e.goalType, state), $"Start goal must be FALSE for {e.id}");

                state.ApplySequence(sol);
                TestAssert.True(GoalPredicates.Evaluate(e.goalType, state), $"End goal must be TRUE for {e.id}");
                TestAssert.True(state.HasValidColorCounts(), $"Color counts preserved for {e.id}");

                bool[] mask = HighlightMasks.Build(e.highlightMode);
                TestAssert.True(mask != null && mask.Length == 54, $"Valid highlight mask for {e.id}");
                stagesPresent.Add(e.stage);
            }

            foreach (string requiredStage in GoalPredicates.BeginnerStageOrder)
            {
                TestAssert.True(stagesPresent.Contains(requiredStage), $"Beginner contains stage {requiredStage}");
            }
        }

        private static void TestLearnSession()
        {
            var entry = new AlgorithmEntryDto
            {
                id = "test-sune",
                setId = "oll",
                stage = "Test",
                name = "Sune Test",
                goalType = "Solved",
                setupMoves = "R U2 R' U' R U' R'",
                solutionMoves = "R U R' U R U2 R'",
                highlightMode = "topFace"
            };

            var session = new LearnSession();
            PracticeRecordDto completedRecord = null;
            session.OnAttemptCompleted += r => completedRecord = r;

            CubeState cube = session.LoadCase(entry, true);
            TestAssert.True(session.HighlightEnabled, "Default highlight on");
            TestAssert.False(session.UsedHint, "usedHint initially false");
            TestAssert.False(session.IsOffPath, "Not off path initially");

            // Step 1: correct move R
            MoveToken m0 = MoveNotationParser.ParseToken("R");
            cube.Apply(m0);
            session.NotifyUserMove(m0, cube);
            TestAssert.Equal(1, session.ExpectedIndex, "ExpectedIndex advances on correct move");
            TestAssert.False(session.IsOffPath, "Still on path");

            // Wrong move F pushes off-path
            MoveToken wrong = MoveNotationParser.ParseToken("F");
            cube.Apply(wrong);
            session.NotifyUserMove(wrong, cube);
            TestAssert.True(session.IsOffPath, "Wrong move sets off-path");
            TestAssert.Equal(1, session.OffPathCount, "Off-path count 1");

            // Hint while off-path points to recovery inverse F' and latches usedHint
            HintInfo hint = session.RevealNextStep();
            TestAssert.True(session.UsedHint, "RevealNextStep latches usedHint");
            TestAssert.True(hint.IsRecovery, "Hint marks recovery mode");
            TestAssert.Equal(MoveNotationParser.ParseToken("F'"), hint.TargetMove, "Hint targets F' recovery");

            // Manual inverse move F' pops off-path automatically!
            MoveToken manualRecovery = MoveNotationParser.ParseToken("F'");
            cube.Apply(manualRecovery);
            session.NotifyUserMove(manualRecovery, cube);
            TestAssert.False(session.IsOffPath, "Manual inverse returns on-path");
            TestAssert.Equal(0, session.OffPathCount, "Off-path count 0");
            TestAssert.True(session.UsedHint, "usedHint remains sticky after recovery");

            // Undo pops off-path first, then main progress.
            MoveToken w2 = MoveNotationParser.ParseToken("D");
            cube.Apply(w2);
            session.NotifyUserMove(w2, cube);
            TestAssert.True(session.TryUndoLast(out MoveToken undo1), "Undo off-path succeeds");
            TestAssert.Equal(MoveNotationParser.ParseToken("D'"), undo1, "Undo pops D'");
            cube.Apply(undo1);
            TestAssert.Equal(0, session.OffPathCount, "Off-path empty after undo");

            TestAssert.True(session.TryUndoLast(out MoveToken undo2), "Undo expected step succeeds");
            TestAssert.Equal(MoveNotationParser.ParseToken("R'"), undo2, "Undo pops R'");
            cube.Apply(undo2);
            TestAssert.Equal(0, session.ExpectedIndex, "ExpectedIndex back to 0");
            TestAssert.True(session.UsedHint, "usedHint still sticky after Undo");

            // Off-path stack bounded at 100
            for (int i = 0; i < 120; i++)
            {
                MoveToken spam = MoveNotationParser.ParseToken(i % 2 == 0 ? "L" : "D");
                cube.Apply(spam);
                session.NotifyUserMove(spam, cube);
            }
            TestAssert.Equal(LearnSession.MaxOffPathDepth, session.OffPathCount, "Off-path capped at 100");
            TestAssert.True(session.OffPathOverflowed, "Overflow flag set past depth 100");
            HintInfo overflowHint = session.RevealNextStep();
            TestAssert.True(overflowHint.HasHint && overflowHint.IsRecovery && overflowHint.Message.Contains("Reset Case"), "Overflow hint directs user to Reset Case");

            // Reset clears usedHint, off-path, and overflow flag.
            cube = session.ResetCase();
            TestAssert.False(session.UsedHint, "Reset clears usedHint");
            TestAssert.Equal(0, session.OffPathCount, "Reset clears off-path");
            TestAssert.False(session.OffPathOverflowed, "Reset clears overflow flag");

            // Complete case cleanly and verify sticky usedHint when revealed once.
            session.RevealNextStep();
            foreach (MoveToken step in session.SolutionTokens)
            {
                cube.Apply(step);
                session.NotifyUserMove(step, cube);
            }
            TestAssert.True(session.IsCompleted, "Case completed");
            TestAssert.True(completedRecord != null, "Record emitted");
            TestAssert.True(completedRecord.usedHint, "usedHint preserved on completed record");

            // Goal wins even when off-path (solve directly via alternate path).
            CubeState altCube = session.LoadCase(new AlgorithmEntryDto
            {
                id = "alt-goal",
                goalType = "Solved",
                setupMoves = "U",
                solutionMoves = "U'"
            }, false);
            MoveToken u = MoveNotationParser.ParseToken("U");
            // 3x U from U gives U^4 == Solved, while expected move was U'.
            for (int i = 0; i < 3; i++)
            {
                altCube.Apply(u);
                session.NotifyUserMove(u, altCube);
            }
            TestAssert.True(session.IsCompleted, "Goal wins even when reached via alternate off-path sequence");
            TestAssert.Equal(0, session.OffPathCount, "Off-path cleared on completion");
        }

        private static void TestUrlAllowlist()
        {
            // Default compiled allowlist MUST be empty & fail-closed.
            TestAssert.Equal(0, UrlAllowlistPolicy.Default.VerifiedCount, "Default allowlist is empty");
            TestAssert.False(UrlAllowlistPolicy.Default.TryGetCanonicalUrl("https://www.youtube.com/watch?v=dQw4w9WgXcQ", out _), "Default rejects even valid YouTube URL");
            TestAssert.False(UrlAllowlistPolicy.Default.TryGetCanonicalUrl("", out _), "Default rejects empty");

            // Synthetic test-only allowlist (NEVER shipped in catalog).
            const string validId = "AbCdEf123_-";
            var policy = new UrlAllowlistPolicy(new[] { validId });

            // Accept exact hosts & reconstruct canonical URL (stripping extra params).
            string[] accepted =
            {
                $"https://www.youtube.com/watch?v={validId}",
                $"https://youtube.com/watch?v={validId}&t=42s",
                $"https://m.youtube.com/watch?v={validId}",
                $"https://youtu.be/{validId}",
                $"https://www.youtube.com:443/watch?v={validId}"
            };
            foreach (string raw in accepted)
            {
                TestAssert.True(policy.TryGetCanonicalUrl(raw, out string canonical), $"Should accept: {raw}");
                TestAssert.Equal($"https://www.youtube.com/watch?v={validId}", canonical, $"Canonicalized: {raw}");
            }

            // Reject unsafe/spoofed/search/malformed URLs.
            string[] rejected =
            {
                $"http://www.youtube.com/watch?v={validId}",
                $"javascript:alert(1)",
                $"file:///etc/passwd",
                $"data:text/html,hi",
                $"https://www.youtube.com:8443/watch?v={validId}",
                $"https://user@www.youtube.com/watch?v={validId}",
                $"https://youtube.com@evil.com/watch?v={validId}",
                $"https://evil-youtube.com/watch?v={validId}",
                $"https://youtube.com.evil.com/watch?v={validId}",
                $"https://www.youtube.com/results?search_query=rubiks+cube",
                $"https://www.youtube.com/playlist?list=PL1234567890",
                $"https://www.youtube.com/watch?v=UNLISTED123",
                $"https://www.youtube.com/watch?v=short",
                $"https://www.youtube.com/watch?v={validId}&v={validId}",
                $"https://www.youtube.com/watch?v={validId}\n",
                $"https://www.youtube.com/watch?v={validId}%0a",
                $"https://www.youtube.com/../watch?v={validId}",
                $"https://www.youtube.com\\watch?v={validId}",
                $"https://www.youtube.com/%2e%2e/watch?v={validId}",
                $"https://www.youtube.com/watch%2fv={validId}"
            };
            foreach (string raw in rejected)
            {
                TestAssert.False(policy.TryGetCanonicalUrl(raw, out _), $"Should reject: {raw}");
            }

            // Constructor rejects trailing newline IDs via \A...\z anchor.
            var newlinePolicy = new UrlAllowlistPolicy(new[] { validId + "\n" });
            TestAssert.Equal(0, newlinePolicy.VerifiedCount, "Constructor rejects ID with trailing newline");
        }
    }
}
