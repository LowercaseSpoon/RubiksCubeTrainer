using System;

namespace RubiksCubeTrainer.Core
{
    [Serializable]
    public sealed class AlgorithmCatalogDto
    {
        public int schemaVersion = 1;
        public string setId = string.Empty;
        public AlgorithmEntryDto[] entries = Array.Empty<AlgorithmEntryDto>();
    }

    [Serializable]
    public sealed class AlgorithmEntryDto
    {
        public string id = string.Empty;
        public string setId = string.Empty;
        public string stage = string.Empty;
        public string name = string.Empty;
        public string description = string.Empty;
        public string goalType = "Solved";
        public string setupMoves = string.Empty;
        public string solutionMoves = string.Empty;
        public string highlightMode = "none";
        public string youtubeUrl = string.Empty;
        public string youtubeLabel = string.Empty;
    }
}
