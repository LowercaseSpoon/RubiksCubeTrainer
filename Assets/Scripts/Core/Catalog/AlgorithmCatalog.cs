using System;
using System.Collections.Generic;

namespace RubiksCubeTrainer.Core
{
    public sealed class AlgorithmCatalog
    {
        private readonly Dictionary<string, List<AlgorithmEntryDto>> _bySet =
            new Dictionary<string, List<AlgorithmEntryDto>>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyCollection<string> SetIds => _bySet.Keys;

        public void LoadSet(string rawJson, IJsonSerializer serializer)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                throw new InvalidOperationException("Algorithm catalog JSON is empty or null.");
            }

            AlgorithmCatalogDto dto = serializer.Deserialize<AlgorithmCatalogDto>(rawJson);
            if (dto == null || string.IsNullOrWhiteSpace(dto.setId))
            {
                throw new InvalidOperationException("Algorithm catalog JSON missing setId.");
            }

            var list = new List<AlgorithmEntryDto>();
            if (dto.entries != null)
            {
                for (int i = 0; i < dto.entries.Length; i++)
                {
                    if (dto.entries[i] != null)
                    {
                        list.Add(dto.entries[i]);
                    }
                }
            }
            _bySet[dto.setId] = list;
        }

        public IReadOnlyList<AlgorithmEntryDto> GetSet(string setId)
        {
            if (setId != null && _bySet.TryGetValue(setId, out List<AlgorithmEntryDto> list))
            {
                return list;
            }
            return Array.Empty<AlgorithmEntryDto>();
        }

        public List<AlgorithmEntryDto> Filter(string setId, string stageFilter = null, string searchQuery = null)
        {
            IReadOnlyList<AlgorithmEntryDto> source = GetSet(setId);
            var result = new List<AlgorithmEntryDto>();
            string q = searchQuery?.Trim() ?? string.Empty;

            for (int i = 0; i < source.Count; i++)
            {
                AlgorithmEntryDto e = source[i];
                if (!string.IsNullOrEmpty(stageFilter) &&
                    !string.Equals(e.stage, stageFilter, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (q.Length > 0)
                {
                    bool hit =
                        ContainsIgnoreCase(e.name, q) ||
                        ContainsIgnoreCase(e.id, q) ||
                        ContainsIgnoreCase(e.stage, q) ||
                        ContainsIgnoreCase(e.description, q) ||
                        ContainsIgnoreCase(e.solutionMoves, q);
                    if (!hit) continue;
                }

                result.Add(e);
            }

            return result;
        }

        public List<string> GetStages(string setId)
        {
            IReadOnlyList<AlgorithmEntryDto> source = GetSet(setId);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ordered = new List<string>();
            for (int i = 0; i < source.Count; i++)
            {
                if (!string.IsNullOrEmpty(source[i].stage) && seen.Add(source[i].stage))
                {
                    ordered.Add(source[i].stage);
                }
            }
            return ordered;
        }

        public static List<string> GetRequiredExtraControlGroups(AlgorithmEntryDto entry)
        {
            var result = new List<string>();
            if (entry == null || string.IsNullOrWhiteSpace(entry.solutionMoves))
            {
                return result;
            }

            if (!MoveNotationParser.TryParseSequence(entry.solutionMoves, out List<MoveToken> tokens, out _))
            {
                return result;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < tokens.Count; i++)
            {
                string group = MoveDefinitions.GetExtraControlGroup(tokens[i].Base);
                if (!string.IsNullOrEmpty(group) && seen.Add(group))
                {
                    result.Add(group);
                }
            }
            return result;
        }

        private static bool ContainsIgnoreCase(string haystack, string needle)
        {
            return !string.IsNullOrEmpty(haystack) &&
                   haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
