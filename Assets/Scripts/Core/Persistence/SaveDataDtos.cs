using System;

namespace RubiksCubeTrainer.Core
{
    public static class SaveConstants
    {
        public const int CurrentSchemaVersion = 1;
        public const int MaxReadBytes = 1_048_576; // 1 MB hard cap
        public const int MaxRecords = 500;
        public const int MaxCorruptBackups = 3;
        public const string SaveFileName = "save_v1.json";
    }

    /// <summary>
    /// Flat UnityEngine.JsonUtility-compatible root DTO (public fields only,
    /// no dictionaries, no nullables, no polymorphic lists).
    /// Compatible with System.Text.Json (IncludeFields = true) in CoreTests.
    /// </summary>
    [Serializable]
    public sealed class SaveDataDto
    {
        public int schemaVersion = SaveConstants.CurrentSchemaVersion;
        public UserPreferencesDto preferences = new UserPreferencesDto();
        public PracticeRecordDto[] records = Array.Empty<PracticeRecordDto>();
    }

    [Serializable]
    public sealed class UserPreferencesDto
    {
        public bool hasCompletedOnboarding;
        public string skillLevel = "CompleteBeginner";
        public string learningGoal = "SolveFirstCube";
        public string recommendedSetId = "beginner";
        public string guidanceLevel = "Guided";
        public bool highlightEnabled = true;
    }

    [Serializable]
    public sealed class PracticeRecordDto
    {
        public string mode = "playground";
        public string caseId = "scramble";
        public long elapsedMs;
        public int moveCount;
        public bool usedHint;
        public string timestampUtc = string.Empty;
    }
}
