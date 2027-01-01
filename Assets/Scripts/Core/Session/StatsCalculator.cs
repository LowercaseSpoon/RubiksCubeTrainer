using System;
using System.Collections.Generic;

namespace RubiksCubeTrainer.Core
{
    public readonly struct AttemptStats
    {
        public readonly int TotalCount;
        public readonly int CleanCount;
        public readonly int HintedCount;
        public readonly bool HasCleanBest;
        public readonly long CleanBestMs;
        public readonly bool HasAnyBest;
        public readonly long BestMs;
        public readonly long AverageMs;
        public readonly bool AverageIncludesHinted;

        public AttemptStats(
            int totalCount,
            int cleanCount,
            int hintedCount,
            bool hasCleanBest,
            long cleanBestMs,
            bool hasAnyBest,
            long bestMs,
            long averageMs,
            bool averageIncludesHinted)
        {
            TotalCount = totalCount;
            CleanCount = cleanCount;
            HintedCount = hintedCount;
            HasCleanBest = hasCleanBest;
            CleanBestMs = cleanBestMs;
            HasAnyBest = hasAnyBest;
            BestMs = bestMs;
            AverageMs = averageMs;
            AverageIncludesHinted = averageIncludesHinted;
        }
    }

    public static class StatsCalculator
    {
        public static AttemptStats Compute(IReadOnlyList<PracticeRecordDto> records, string modeFilter = null, string caseIdFilter = null)
        {
            if (records == null || records.Count == 0)
            {
                return default;
            }

            int total = 0;
            int clean = 0;
            int hinted = 0;
            long cleanBest = long.MaxValue;
            long anyBest = long.MaxValue;
            long sum = 0;

            for (int i = 0; i < records.Count; i++)
            {
                PracticeRecordDto r = records[i];
                if (r == null) continue;
                if (modeFilter != null && !string.Equals(r.mode, modeFilter, StringComparison.Ordinal)) continue;
                if (caseIdFilter != null && !string.Equals(r.caseId, caseIdFilter, StringComparison.Ordinal)) continue;
                long ms = Math.Max(0L, r.elapsedMs);
                // Clamp individual records to prevent overflow when averaging tampered data.
                if (ms > 86_400_000L * 365L) ms = 86_400_000L * 365L;

                total++;
                sum += ms;
                if (ms < anyBest) anyBest = ms;

                if (r.usedHint)
                {
                    hinted++;
                }
                else
                {
                    clean++;
                    if (ms < cleanBest) cleanBest = ms;
                }
            }

            if (total == 0)
            {
                return default;
            }

            return new AttemptStats(
                totalCount: total,
                cleanCount: clean,
                hintedCount: hinted,
                hasCleanBest: clean > 0,
                cleanBestMs: clean > 0 ? cleanBest : 0L,
                hasAnyBest: true,
                bestMs: anyBest,
                averageMs: sum / total,
                averageIncludesHinted: hinted > 0);
        }
    }
}
