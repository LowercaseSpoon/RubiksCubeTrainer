using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RubiksCubeTrainer.Core;

namespace RubiksCubeTrainer.CoreTests
{
    internal static class Stage4Tests
    {
        public static void RegisterAll(Action<string, Action> run)
        {
            run("T-CORE-09: Full CFOP catalog math proof (41 F2L + 57 OLL + 21 PLL, uniqueness, zero trailing AUF)", TestCfopCatalog);
            run("T-CORE-09: Catalog filter/search & empty results", TestCatalogFilter);
        }

        private static void TestCfopCatalog()
        {
            string root = Stage3Tests.FindRepoRoot();
            var serializer = new SystemTextJsonAdapter();
            var catalog = new AlgorithmCatalog();

            string[] sets = { "f2l", "oll", "pll" };
            foreach (string setId in sets)
            {
                string path = Path.Combine(root, "Assets", "Resources", "Algorithms", setId + ".json");
                TestAssert.True(File.Exists(path), $"Missing {setId}.json");
                catalog.LoadSet(File.ReadAllText(path), serializer);
            }

            IReadOnlyList<AlgorithmEntryDto> f2l = catalog.GetSet("f2l");
            IReadOnlyList<AlgorithmEntryDto> oll = catalog.GetSet("oll");
            IReadOnlyList<AlgorithmEntryDto> pll = catalog.GetSet("pll");

            TestAssert.Equal(41, f2l.Count, "Exact 41 F2L cases");
            TestAssert.Equal(57, oll.Count, "Exact 57 OLL cases");
            TestAssert.Equal(21, pll.Count, "Exact 21 PLL cases");

            var allIds = new HashSet<string>(StringComparer.Ordinal);

            // Verify 41 F2L
            var f2lSetupSigs = new HashSet<string>(StringComparer.Ordinal);
            foreach (AlgorithmEntryDto e in f2l)
            {
                ValidateCommon(e, allIds, "f2l", "F2L");
                CubeState st = CubeState.CreateSolved();
                st.ApplySequence(e.setupMoves);
                TestAssert.True(GoalPredicates.IsCrossSolved(st), $"F2L {e.id} preserves cross at start");
                TestAssert.False(GoalPredicates.IsF2LSolved(st), $"F2L {e.id} not already solved at start");
                TestAssert.True(f2lSetupSigs.Add(st.ToSignature()), $"F2L {e.id} unique setup state");
                st.ApplySequence(e.solutionMoves);
                TestAssert.True(GoalPredicates.IsF2LSolved(st), $"F2L {e.id} solves F2L at end");
                TestAssert.True(st.HasValidColorCounts(), $"F2L {e.id} preserves color counts");
            }

            // Verify 57 OLL
            var ollMasks = new HashSet<string>(StringComparer.Ordinal);
            foreach (AlgorithmEntryDto e in oll)
            {
                ValidateCommon(e, allIds, "oll", "OLL");
                CubeState st = CubeState.CreateSolved();
                st.ApplySequence(e.setupMoves);
                TestAssert.True(GoalPredicates.IsF2LSolved(st), $"OLL {e.id} preserves F2L at start");
                TestAssert.False(GoalPredicates.IsTopFaceOriented(st), $"OLL {e.id} U face not already oriented at start");
                TestAssert.True(ollMasks.Add(CanonicalOllMask(st)), $"OLL {e.id} unique 21-sticker mask");
                st.ApplySequence(e.solutionMoves);
                TestAssert.True(GoalPredicates.IsOllSolved(st), $"OLL {e.id} solves OLL & preserves F2L");
                TestAssert.True(st.HasValidColorCounts(), $"OLL {e.id} preserves color counts");
            }

            // Verify 21 PLL (strict ZERO trailing AUF!)
            var pllSigs = new HashSet<string>(StringComparer.Ordinal);
            foreach (AlgorithmEntryDto e in pll)
            {
                ValidateCommon(e, allIds, "pll", "PLL");
                CubeState st = CubeState.CreateSolved();
                st.ApplySequence(e.setupMoves);
                TestAssert.True(GoalPredicates.IsOllSolved(st), $"PLL {e.id} preserves F2L+OLL at start");
                TestAssert.False(st.IsCubeSolved(), $"PLL {e.id} not already solved at start");
                TestAssert.True(pllSigs.Add(CanonicalPllSignature(st)), $"PLL {e.id} unique permutation pattern");
                st.ApplySequence(e.solutionMoves);
                TestAssert.True(st.IsCubeSolved(), $"PLL {e.id} EXACT solved state (zero trailing AUF)");
                TestAssert.True(st.HasValidColorCounts(), $"PLL {e.id} preserves color counts");
            }
        }

        private static void TestCatalogFilter()
        {
            string root = Stage3Tests.FindRepoRoot();
            var catalog = new AlgorithmCatalog();
            catalog.LoadSet(File.ReadAllText(Path.Combine(root, "Assets", "Resources", "Algorithms", "pll.json")), new SystemTextJsonAdapter());

            List<AlgorithmEntryDto> tPerm = catalog.Filter("pll", null, "T Perm");
            TestAssert.Equal(1, tPerm.Count, "Search finds T Perm");
            TestAssert.Equal("pll-t", tPerm[0].id, "T Perm ID");

            List<AlgorithmEntryDto> edges = catalog.Filter("pll", "Edges Only", null);
            TestAssert.Equal(4, edges.Count, "4 EPLL cases");

            List<AlgorithmEntryDto> none = catalog.Filter("pll", null, "zzzz-no-such-case");
            TestAssert.Equal(0, none.Count, "Empty filter returns 0");

            // Contextual extra controls check
            List<string> hExtras = AlgorithmCatalog.GetRequiredExtraControlGroups(catalog.Filter("pll", null, "H Perm")[0]);
            TestAssert.Equal(1, hExtras.Count, "H Perm requires M group");
            TestAssert.Equal("M", hExtras[0], "H Perm group is M");

            List<string> tExtras = AlgorithmCatalog.GetRequiredExtraControlGroups(tPerm[0]);
            TestAssert.Equal(0, tExtras.Count, "T Perm requires only outer 18 moves");
        }

        private static void ValidateCommon(AlgorithmEntryDto e, HashSet<string> ids, string expectedSet, string expectedGoal)
        {
            TestAssert.True(ids.Add(e.id), $"Unique ID: {e.id}");
            TestAssert.Equal(expectedSet, e.setId, $"SetId for {e.id}");
            TestAssert.Equal(expectedGoal, e.goalType, $"GoalType for {e.id}");
            TestAssert.False(string.IsNullOrWhiteSpace(e.name), $"Name for {e.id}");
            TestAssert.False(string.IsNullOrWhiteSpace(e.stage), $"Stage for {e.id}");
            TestAssert.Equal(string.Empty, e.youtubeUrl, $"Empty unverified YouTube URL for {e.id}");
            TestAssert.False(UrlAllowlistPolicy.Default.TryGetCanonicalUrl(e.youtubeUrl, out _), $"URL gate blocks {e.id}");
            TestAssert.True(MoveNotationParser.ParseSequence(e.solutionMoves).Count > 0, $"Non-empty solution for {e.id}");
        }

        private static string CanonicalOllMask(CubeState s)
        {
            MoveToken u = MoveNotationParser.ParseToken("U");
            CubeState cur = s.Clone();
            string best = null;

            for (int r = 0; r < 4; r++)
            {
                FaceColor uc = cur.GetCenterColor(CubeFace.U);
                var sb = new StringBuilder(21);
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                        sb.Append(cur.GetColor(new Int3(x, 1, z), Int3.Up) == uc ? '1' : '0');
                for (int x = -1; x <= 1; x++)
                {
                    sb.Append(cur.GetColor(new Int3(x, 1, -1), Int3.Front) == uc ? '1' : '0');
                    sb.Append(cur.GetColor(new Int3(x, 1, 1), Int3.Back) == uc ? '1' : '0');
                }
                for (int z = -1; z <= 1; z++)
                {
                    sb.Append(cur.GetColor(new Int3(1, 1, z), Int3.Right) == uc ? '1' : '0');
                    sb.Append(cur.GetColor(new Int3(-1, 1, z), Int3.Left) == uc ? '1' : '0');
                }

                string m = sb.ToString();
                if (best == null || string.CompareOrdinal(m, best) < 0) best = m;
                cur.Apply(u);
            }
            return best;
        }

        private static string CanonicalPllSignature(CubeState s)
        {
            FaceletKey[] ring =
            {
                new FaceletKey(new Int3(-1, 1, -1), Int3.Front),
                new FaceletKey(new Int3(0, 1, -1), Int3.Front),
                new FaceletKey(new Int3(1, 1, -1), Int3.Front),
                new FaceletKey(new Int3(1, 1, -1), Int3.Right),
                new FaceletKey(new Int3(1, 1, 0), Int3.Right),
                new FaceletKey(new Int3(1, 1, 1), Int3.Right),
                new FaceletKey(new Int3(1, 1, 1), Int3.Back),
                new FaceletKey(new Int3(0, 1, 1), Int3.Back),
                new FaceletKey(new Int3(-1, 1, 1), Int3.Back),
                new FaceletKey(new Int3(-1, 1, 1), Int3.Left),
                new FaceletKey(new Int3(-1, 1, 0), Int3.Left),
                new FaceletKey(new Int3(-1, 1, -1), Int3.Left)
            };

            MoveToken u = MoveNotationParser.ParseToken("U");
            MoveToken y = MoveNotationParser.ParseToken("y");
            CubeState curY = s.Clone();
            string best = null;

            for (int ry = 0; ry < 4; ry++)
            {
                CubeState curU = curY.Clone();
                for (int ru = 0; ru < 4; ru++)
                {
                    var map = new Dictionary<FaceColor, char>();
                    var sb = new StringBuilder(12);
                    for (int i = 0; i < ring.Length; i++)
                    {
                        FaceColor c = curU.GetColor(ring[i].Position, ring[i].Normal);
                        if (!map.TryGetValue(c, out char ch))
                        {
                            ch = (char)('0' + map.Count);
                            map[c] = ch;
                        }
                        sb.Append(ch);
                    }
                    string sig = sb.ToString();
                    if (best == null || string.CompareOrdinal(sig, best) < 0) best = sig;
                    curU.Apply(u);
                }
                curY.Apply(y);
            }
            return best;
        }
    }
}
