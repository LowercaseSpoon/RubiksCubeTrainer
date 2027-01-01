using System;
using System.IO;
using NUnit.Framework;
using RubiksCubeTrainer.Core;
using RubiksCubeTrainer.Runtime;

namespace RubiksCubeTrainer.Tests.EditMode
{
    public sealed class JsonUtilityParityTests
    {
        [Test]
        public void SaveDataDto_RoundTripsThroughUnityJsonUtility()
        {
            var dto = new SaveDataDto
            {
                schemaVersion = SaveConstants.CurrentSchemaVersion,
                preferences = new UserPreferencesDto
                {
                    hasCompletedOnboarding = true,
                    skillLevel = "IntermediateCFOP",
                    learningGoal = "ImproveF2L",
                    recommendedSetId = "f2l",
                    guidanceLevel = "Standard",
                    highlightEnabled = false
                },
                records = new[]
                {
                    new PracticeRecordDto
                    {
                        mode = "playground",
                        caseId = "scramble",
                        elapsedMs = 12345,
                        moveCount = 54,
                        usedHint = false,
                        timestampUtc = "2027-01-01T12:00:00Z"
                    },
                    new PracticeRecordDto
                    {
                        mode = "learn",
                        caseId = "pll-t",
                        elapsedMs = 3456,
                        moveCount = 14,
                        usedHint = true,
                        timestampUtc = "2027-01-01T12:01:00Z"
                    }
                }
            };

            var serializer = new UnityJsonSerializer();
            string json = serializer.Serialize(dto);
            SaveDataDto decoded = serializer.Deserialize<SaveDataDto>(json);

            Assert.IsNotNull(decoded);
            Assert.AreEqual(1, decoded.schemaVersion);
            Assert.IsTrue(decoded.preferences.hasCompletedOnboarding);
            Assert.AreEqual("f2l", decoded.preferences.recommendedSetId);
            Assert.IsFalse(decoded.preferences.highlightEnabled);
            Assert.AreEqual(2, decoded.records.Length);
            Assert.AreEqual(12345L, decoded.records[0].elapsedMs);
            Assert.IsTrue(decoded.records[1].usedHint);
            Assert.AreEqual("pll-t", decoded.records[1].caseId);
        }

        [Test]
        public void LocalFileStore_AtomicWriteAndCorruptRecovery()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "rct_store_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                var repo = new SaveRepository(new LocalFileStore(tempDir), new UnityJsonSerializer());
                repo.AddRecord(new PracticeRecordDto
                {
                    mode = "playground",
                    caseId = "scramble",
                    elapsedMs = 8888,
                    moveCount = 40,
                    usedHint = false,
                    timestampUtc = "2027-01-01T00:00:00Z"
                });

                Assert.IsFalse(File.Exists(Path.Combine(tempDir, "save_v1.json.tmp")));

                var repo2 = new SaveRepository(new LocalFileStore(tempDir), new UnityJsonSerializer());
                repo2.Load();
                Assert.AreEqual(1, repo2.Data.records.Length);
                Assert.AreEqual(8888L, repo2.Data.records[0].elapsedMs);

                // Seed corrupt JSON and verify non-crashing recovery + backup.
                File.WriteAllText(Path.Combine(tempDir, SaveConstants.SaveFileName), "{truncated");
                repo2.Load();
                Assert.IsNotEmpty(repo2.RecoveryBannerMessage);
                Assert.AreEqual(0, repo2.Data.records.Length);
                Assert.AreEqual(1, Directory.GetFiles(tempDir, "save_v1.corrupt.*").Length);

                repo2.ResetLocalData();
                Assert.IsFalse(File.Exists(Path.Combine(tempDir, SaveConstants.SaveFileName)));
                Assert.AreEqual(0, Directory.GetFiles(tempDir, "save_v1.corrupt.*").Length);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }
    }
}
