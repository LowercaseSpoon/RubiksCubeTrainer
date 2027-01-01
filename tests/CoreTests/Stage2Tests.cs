using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using RubiksCubeTrainer.Core;

namespace RubiksCubeTrainer.CoreTests
{
    internal sealed class SystemTextJsonAdapter : IJsonSerializer
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            IncludeFields = true
        };

        public string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);
        public T Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
    }

    internal sealed class MemoryFileStore : IFileStore
    {
        public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
        public bool FailNextTempWrite;

        public bool Exists(string fileName) => Files.ContainsKey(fileName);
        public long GetByteLength(string fileName) => Files.TryGetValue(fileName, out byte[] b) ? b.Length : 0L;

        public byte[] ReadBytesLimited(string fileName, int maxBytes)
        {
            if (!Files.TryGetValue(fileName, out byte[] b)) return Array.Empty<byte>();
            int len = Math.Min(b.Length, maxBytes);
            var copy = new byte[len];
            Array.Copy(b, copy, len);
            return copy;
        }

        public void WriteAtomic(string fileName, string content)
        {
            if (FailNextTempWrite)
            {
                FailNextTempWrite = false;
                throw new System.IO.IOException("Simulated temp write failure");
            }
            Files[fileName] = Encoding.UTF8.GetBytes(content ?? string.Empty);
        }

        public void BackupFile(string sourceFileName, string backupFileName)
        {
            if (!Files.TryGetValue(sourceFileName, out byte[] b)) return;
            var copy = new byte[b.Length];
            Array.Copy(b, copy, b.Length);
            Files[backupFileName] = copy;
        }

        public string[] ListFiles(string prefix)
        {
            var list = new List<string>();
            foreach (string key in Files.Keys)
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    list.Add(key);
                }
            }
            return list.ToArray();
        }

        public void DeleteFile(string fileName) => Files.Remove(fileName);
    }

    internal static class Stage2Tests
    {
        public static void RegisterAll(Action<string, Action> run)
        {
            run("T-CORE-03: Scramble generator determinism & 1,000-sweep validity", TestScrambleGenerator);
            run("T-CORE-04: Playground timer state machine & stats", TestPlaygroundSessionAndStats);
            run("T-CORE-05: Persistence round-trip, 1MB cap, 500-record cap, max-3 backups, atomic failure", TestPersistenceRepository);
        }

        private static void TestScrambleGenerator()
        {
            var s1 = ScrambleGenerator.Generate(20, new Random(1234));
            var s2 = ScrambleGenerator.Generate(20, new Random(1234));
            TestAssert.Equal(
                MoveNotationParser.FormatSequence(s1),
                MoveNotationParser.FormatSequence(s2),
                "Same seed gives identical scramble");

            var rng = new Random(99);
            for (int i = 0; i < 1000; i++)
            {
                List<MoveToken> scr = ScrambleGenerator.Generate(20, rng);
                TestAssert.True(ScrambleGenerator.IsValidScramble(scr, 20), $"Scramble #{i} invalid");
            }
        }

        private static void TestPlaygroundSessionAndStats()
        {
            var session = new PlaygroundSession();
            PracticeRecordDto captured = null;
            session.OnSolveCompleted += r => captured = r;

            // Idle moves do not start timer.
            CubeState idle = session.ResetToSolved();
            idle.Apply(MoveNotationParser.ParseToken("R"));
            session.NotifyUserMove(idle);
            TestAssert.Equal(PlaygroundState.Idle, session.Status, "Idle ignores free move");
            TestAssert.Equal(0L, session.ElapsedMs, "Idle elapsed remains 0");

            // Scramble prepares state without starting timer.
            CubeState scrambled = session.StartNewScramble(1, new Random(7));
            List<MoveToken> scrTokens = MoveNotationParser.ParseSequence(session.CurrentScrambleNotation);
            TestAssert.Equal(PlaygroundState.Scrambled, session.Status, "Scrambled state");
            session.Tick(5.0);
            TestAssert.Equal(0L, session.ElapsedMs, "Timer does not tick before first move");

            // First non-solving move starts timer.
            CubeState working = scrambled.Clone();
            working.Apply(MoveNotationParser.ParseToken("U"));
            session.NotifyUserMove(working);
            TestAssert.Equal(PlaygroundState.Running, session.Status, "First move starts timer");
            session.Tick(1.25);
            TestAssert.True(session.ElapsedMs >= 1200, "Timer ticks while running");

            // Reset discards without saving.
            session.ResetToSolved();
            TestAssert.Equal(PlaygroundState.Idle, session.Status, "Reset goes to Idle");
            TestAssert.Equal(null, captured, "Reset does not emit solve");

            // Solve completes cleanly and emits record.
            CubeState scr2 = session.StartNewScramble(2, new Random(11));
            List<MoveToken> inv = MoveNotationParser.InvertSequence(MoveNotationParser.ParseSequence(session.CurrentScrambleNotation));
            session.NotifyUserMove(ApplyOne(scr2, inv[0]));
            session.Tick(2.5);
            session.NotifyUserMove(ApplyOne(scr2, inv[1]));
            TestAssert.Equal(PlaygroundState.Solved, session.Status, "Solve transitions to Solved");
            TestAssert.True(captured != null, "Solve record emitted");
            TestAssert.Equal("playground", captured.mode, "Record mode");
            TestAssert.False(captured.usedHint, "Playground usedHint false");
            TestAssert.Equal(2, captured.moveCount, "Record moveCount");
            TestAssert.Equal(2500L, captured.elapsedMs, "Record elapsedMs");

            // Empty stats safety
            AttemptStats empty = StatsCalculator.Compute(Array.Empty<PracticeRecordDto>());
            TestAssert.Equal(0, empty.TotalCount, "Empty stats count 0");
            TestAssert.Equal(0L, empty.AverageMs, "Empty stats avg 0");

            // Hinted vs clean stats
            var list = new[]
            {
                new PracticeRecordDto { mode = "learn", caseId = "c1", elapsedMs = 4000, usedHint = false },
                new PracticeRecordDto { mode = "learn", caseId = "c1", elapsedMs = 2000, usedHint = true }
            };
            AttemptStats s = StatsCalculator.Compute(list, "learn", "c1");
            TestAssert.True(s.HasCleanBest, "Has clean best");
            TestAssert.Equal(4000L, s.CleanBestMs, "Clean best excludes hinted 2000");
            TestAssert.Equal(2000L, s.BestMs, "Overall best is 2000");
            TestAssert.Equal(3000L, s.AverageMs, "Average is mean of both");
            TestAssert.True(s.AverageIncludesHinted, "Average labeled as incl. hinted");
        }

        private static CubeState ApplyOne(CubeState state, MoveToken move)
        {
            state.Apply(move);
            return state;
        }

        private static void TestPersistenceRepository()
        {
            var store = new MemoryFileStore();
            var serializer = new SystemTextJsonAdapter();
            DateTime clock = new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            var repo = new SaveRepository(store, serializer, () => clock);

            // Fresh load returns defaults.
            SaveDataDto fresh = repo.Load();
            TestAssert.Equal(1, fresh.schemaVersion, "Default schemaVersion");
            TestAssert.Equal(0, fresh.records.Length, "Default records empty");
            TestAssert.Equal(string.Empty, repo.RecoveryBannerMessage, "No recovery banner on fresh");

            // Add 505 records -> capped at 500 newest.
            for (int i = 0; i < 505; i++)
            {
                repo.AddRecord(new PracticeRecordDto { mode = "playground", caseId = $"s-{i}", elapsedMs = 1000 + i, moveCount = 20 });
            }
            TestAssert.Equal(SaveConstants.MaxRecords, repo.Data.records.Length, "500 record cap enforced");
            TestAssert.Equal("s-504", repo.Data.records[0].caseId, "Newest kept at index 0");

            // Reload preserves data.
            var repoReload = new SaveRepository(store, serializer, () => clock);
            repoReload.Load();
            TestAssert.Equal(500, repoReload.Data.records.Length, "Reload preserves 500 records");

            // Simulated write failure leaves prior saved JSON intact.
            byte[] beforeBytes = (byte[])store.Files[SaveConstants.SaveFileName].Clone();
            store.FailNextTempWrite = true;
            bool threw = false;
            try
            {
                repoReload.AddRecord(new PracticeRecordDto { mode = "playground", caseId = "fail", elapsedMs = 100 });
            }
            catch (System.IO.IOException)
            {
                threw = true;
            }
            TestAssert.True(threw, "Write failure throws cleanly");
            TestAssert.Equal(Encoding.UTF8.GetString(beforeBytes), Encoding.UTF8.GetString(store.Files[SaveConstants.SaveFileName]), "Prior save intact");

            // Oversized file (> 1 MB) triggers recovery + backup.
            store.Files[SaveConstants.SaveFileName] = new byte[SaveConstants.MaxReadBytes + 1];
            repoReload.Load();
            TestAssert.True(!string.IsNullOrEmpty(repoReload.RecoveryBannerMessage), "Banner set on >1MB file");
            TestAssert.Equal(0, repoReload.Data.records.Length, "Defaults loaded on >1MB file");

            // 4 corrupt recoveries rotate backups down to max 3.
            for (int i = 0; i < 4; i++)
            {
                clock = clock.AddSeconds(1);
                store.Files[SaveConstants.SaveFileName] = Encoding.UTF8.GetBytes("{bad json");
                repoReload.Load();
            }
            string[] baks = store.ListFiles("save_v1.corrupt.");
            TestAssert.Equal(SaveConstants.MaxCorruptBackups, baks.Length, "Max 3 corrupt backups retained");

            // Unsupported future schemaVersion triggers recovery.
            clock = clock.AddSeconds(1);
            store.Files[SaveConstants.SaveFileName] = Encoding.UTF8.GetBytes("{\"schemaVersion\":2,\"preferences\":{},\"records\":[]}");
            repoReload.Load();
            TestAssert.True(!string.IsNullOrEmpty(repoReload.RecoveryBannerMessage), "Banner set on unsupported schemaVersion");
            TestAssert.Equal(1, repoReload.Data.schemaVersion, "Recovered schemaVersion is 1");

            // Oversized caseId/timestampUtc strings are clamped to 64 chars.
            repoReload.AddRecord(new PracticeRecordDto
            {
                mode = "learn",
                caseId = new string('x', 200),
                timestampUtc = new string('t', 200),
                elapsedMs = -50,
                moveCount = -3
            });
            TestAssert.Equal(64, repoReload.Data.records[0].caseId.Length, "caseId clamped to 64");
            TestAssert.Equal(64, repoReload.Data.records[0].timestampUtc.Length, "timestampUtc clamped to 64");
            TestAssert.Equal(0L, repoReload.Data.records[0].elapsedMs, "negative elapsedMs clamped to 0");
            TestAssert.Equal(0, repoReload.Data.records[0].moveCount, "negative moveCount clamped to 0");

            // ResetLocalData removes save and backups.
            repoReload.ResetLocalData();
            TestAssert.False(store.Exists(SaveConstants.SaveFileName), "Save deleted on reset");
            TestAssert.Equal(0, store.ListFiles("save_v1.corrupt.").Length, "Backups deleted on reset");
            TestAssert.Equal(string.Empty, repoReload.RecoveryBannerMessage, "Banner cleared on reset");
        }
    }
}
