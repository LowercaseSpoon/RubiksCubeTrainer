using System;
using System.Collections.Generic;
using System.Text;

namespace RubiksCubeTrainer.Core
{
    /// <summary>
    /// Resilient local save repository enforcing:
    /// - 1 MB hard read cap before decoding
    /// - schemaVersion &amp; range/null validation
    /// - corrupt file backup rotation (max 3 .corrupt.&lt;utc&gt;.bak files)
    /// - non-blocking recovery banner message
    /// - 500-record newest-first history cap
    /// - atomic temp-write + replace/move via IFileStore
    /// Zero System.Threading usage (WebGL-safe).
    /// </summary>
    public sealed class SaveRepository
    {
        private const string CorruptPrefix = "save_v1.corrupt.";
        private readonly IFileStore _store;
        private readonly IJsonSerializer _serializer;
        private readonly Func<DateTime> _utcNow;

        public SaveDataDto Data { get; private set; } = CreateDefaults();
        public string RecoveryBannerMessage { get; private set; } = string.Empty;

        public SaveRepository(IFileStore store, IJsonSerializer serializer, Func<DateTime> utcNow = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public static SaveDataDto CreateDefaults()
        {
            return new SaveDataDto
            {
                schemaVersion = SaveConstants.CurrentSchemaVersion,
                preferences = new UserPreferencesDto(),
                records = Array.Empty<PracticeRecordDto>()
            };
        }

        public SaveDataDto Load()
        {
            RecoveryBannerMessage = string.Empty;

            if (!_store.Exists(SaveConstants.SaveFileName))
            {
                Data = CreateDefaults();
                return Data;
            }

            try
            {
                long byteLen = _store.GetByteLength(SaveConstants.SaveFileName);
                if (byteLen <= 0 || byteLen > SaveConstants.MaxReadBytes)
                {
                    return RecoverFromCorrupt("Saved data was unreadable or exceeded the size limit. Defaults were restored.");
                }

                byte[] bytes = _store.ReadBytesLimited(SaveConstants.SaveFileName, SaveConstants.MaxReadBytes + 1);
                if (bytes == null || bytes.Length == 0 || bytes.Length > SaveConstants.MaxReadBytes)
                {
                    return RecoverFromCorrupt("Saved data was unreadable or exceeded the size limit. Defaults were restored.");
                }

                string json = Encoding.UTF8.GetString(bytes);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return RecoverFromCorrupt("Saved data was empty. Defaults were restored.");
                }

                SaveDataDto parsed = _serializer.Deserialize<SaveDataDto>(json);
                if (parsed == null)
                {
                    return RecoverFromCorrupt("Saved data could not be parsed. Defaults were restored.");
                }

                if (parsed.schemaVersion != SaveConstants.CurrentSchemaVersion)
                {
                    return RecoverFromCorrupt($"Saved data schema v{parsed.schemaVersion} is unsupported. Defaults were restored.");
                }

                Data = Sanitize(parsed);
                return Data;
            }
            catch (Exception)
            {
                return RecoverFromCorrupt("Saved data was corrupted and backed up. Defaults were restored.");
            }
        }

        public void Save()
        {
            Data = Sanitize(Data ?? CreateDefaults());
            string json = _serializer.Serialize(Data);
            _store.WriteAtomic(SaveConstants.SaveFileName, json);
        }

        public void AddRecord(PracticeRecordDto record)
        {
            if (record == null)
            {
                return;
            }

            if (Data == null)
            {
                Data = CreateDefaults();
            }

            var sanitized = SanitizeRecord(record);
            var list = new List<PracticeRecordDto>(Math.Min((Data.records?.Length ?? 0) + 1, SaveConstants.MaxRecords));
            list.Add(sanitized);

            if (Data.records != null)
            {
                for (int i = 0; i < Data.records.Length && list.Count < SaveConstants.MaxRecords; i++)
                {
                    if (Data.records[i] != null)
                    {
                        list.Add(SanitizeRecord(Data.records[i]));
                    }
                }
            }

            Data.records = list.ToArray();
            Save();
        }

        public void UpdatePreferences(UserPreferencesDto prefs)
        {
            if (Data == null)
            {
                Data = CreateDefaults();
            }
            Data.preferences = SanitizePreferences(prefs);
            Save();
        }

        public void DismissRecoveryBanner()
        {
            RecoveryBannerMessage = string.Empty;
        }

        public void ResetLocalData()
        {
            RecoveryBannerMessage = string.Empty;
            Data = CreateDefaults();

            if (_store.Exists(SaveConstants.SaveFileName))
            {
                _store.DeleteFile(SaveConstants.SaveFileName);
            }
            if (_store.Exists(SaveConstants.SaveFileName + ".tmp"))
            {
                _store.DeleteFile(SaveConstants.SaveFileName + ".tmp");
            }

            string[] backups = _store.ListFiles(CorruptPrefix);
            if (backups != null)
            {
                for (int i = 0; i < backups.Length; i++)
                {
                    _store.DeleteFile(backups[i]);
                }
            }
        }

        private SaveDataDto RecoverFromCorrupt(string bannerMessage)
        {
            try
            {
                string stamp = _utcNow().ToString("yyyyMMddTHHmmssfffZ");
                string backupName = $"{CorruptPrefix}{stamp}.bak";
                _store.BackupFile(SaveConstants.SaveFileName, backupName);
                PruneCorruptBackups();
            }
            catch (Exception)
            {
                // Best-effort backup; never crash on recovery path.
            }

            Data = CreateDefaults();
            RecoveryBannerMessage = bannerMessage;
            return Data;
        }

        private void PruneCorruptBackups()
        {
            string[] backups = _store.ListFiles(CorruptPrefix);
            if (backups == null || backups.Length <= SaveConstants.MaxCorruptBackups)
            {
                return;
            }

            Array.Sort(backups, StringComparer.Ordinal);
            int toDelete = backups.Length - SaveConstants.MaxCorruptBackups;
            for (int i = 0; i < toDelete; i++)
            {
                _store.DeleteFile(backups[i]);
            }
        }

        private static SaveDataDto Sanitize(SaveDataDto raw)
        {
            var dto = new SaveDataDto
            {
                schemaVersion = SaveConstants.CurrentSchemaVersion,
                preferences = SanitizePreferences(raw.preferences)
            };

            if (raw.records == null || raw.records.Length == 0)
            {
                dto.records = Array.Empty<PracticeRecordDto>();
                return dto;
            }

            int count = Math.Min(raw.records.Length, SaveConstants.MaxRecords);
            var list = new List<PracticeRecordDto>(count);
            for (int i = 0; i < raw.records.Length && list.Count < SaveConstants.MaxRecords; i++)
            {
                if (raw.records[i] != null)
                {
                    list.Add(SanitizeRecord(raw.records[i]));
                }
            }

            dto.records = list.ToArray();
            return dto;
        }

        private static UserPreferencesDto SanitizePreferences(UserPreferencesDto raw)
        {
            if (raw == null)
            {
                return new UserPreferencesDto();
            }

            string skill = NormalizeSkill(raw.skillLevel);
            string goal = NormalizeGoal(raw.learningGoal);
            string guidance = NormalizeGuidance(raw.guidanceLevel);

            return new UserPreferencesDto
            {
                hasCompletedOnboarding = raw.hasCompletedOnboarding,
                skillLevel = skill,
                learningGoal = goal,
                recommendedSetId = NormalizeSetId(raw.recommendedSetId),
                guidanceLevel = guidance,
                highlightEnabled = raw.highlightEnabled
            };
        }

        private static string NormalizeSkill(string value)
        {
            switch (value)
            {
                case "IntermediateCFOP":
                case "AdvancedCFOP":
                case "CompleteBeginner":
                    return value;
                default:
                    return "CompleteBeginner";
            }
        }

        private static string NormalizeGoal(string value)
        {
            switch (value)
            {
                case "ImproveF2L":
                case "LearnLastLayer":
                case "SolveFirstCube":
                    return value;
                default:
                    return "SolveFirstCube";
            }
        }

        private static string NormalizeGuidance(string value)
        {
            switch (value)
            {
                case "Standard":
                case "Minimal":
                case "Guided":
                    return value;
                default:
                    return "Guided";
            }
        }

        private static PracticeRecordDto SanitizeRecord(PracticeRecordDto raw)
        {
            string cid = string.IsNullOrEmpty(raw.caseId) ? "unknown" : raw.caseId;
            if (cid.Length > 64) cid = cid.Substring(0, 64);
            string ts = raw.timestampUtc ?? string.Empty;
            if (ts.Length > 64) ts = ts.Substring(0, 64);

            return new PracticeRecordDto
            {
                mode = raw.mode == "learn" ? "learn" : "playground",
                caseId = cid,
                elapsedMs = raw.elapsedMs < 0 ? 0L : raw.elapsedMs,
                moveCount = raw.moveCount < 0 ? 0 : raw.moveCount,
                usedHint = raw.usedHint,
                timestampUtc = ts
            };
        }

        private static string NormalizeSetId(string setId)
        {
            switch (setId)
            {
                case "beginner":
                case "f2l":
                case "oll":
                case "pll":
                    return setId;
                default:
                    return "beginner";
            }
        }
    }
}
