using System;
using System.Collections.Generic;
using RubiksCubeTrainer.Core;

namespace RubiksCubeTrainer.CoreTests
{
    internal static class TestAssert
    {
        public static void True(bool condition, string message)
        {
            if (!condition) throw new Exception("ASSERT TRUE FAILED: " + message);
        }

        public static void False(bool condition, string message)
        {
            if (condition) throw new Exception("ASSERT FALSE FAILED: " + message);
        }

        public static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception($"ASSERT EQUAL FAILED: {message} (expected={expected}, actual={actual})");
            }
        }
    }

    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        public static int Main()
        {
            Console.WriteLine("=== RubiksCubeTrainer CoreTests ===");

            Run("T-CORE-01: Western WCA palette & physical chirality", TestWesternPalette);
            Run("T-CORE-01: Move algebra (order, inverse, double, commutativity)", TestMoveAlgebra);
            Run("T-CORE-01: Known algorithm orders (Sexy, R U, Sune, T-Perm)", TestKnownOrders);
            Run("T-CORE-01: Center-relative solved invariant under x/y/z", TestCenterRelativeSolved);
            Run("T-CORE-02: Notation parser accepts valid outer/slice/wide/rotations", TestValidNotation);
            Run("T-CORE-02: Notation parser rejects malformed tokens", TestInvalidNotation);
            Run("T-CORE-02: Outer18Moves completeness", TestOuter18Moves);
            Stage2Tests.RegisterAll(Run);
            Stage3Tests.RegisterAll(Run);
            Stage4Tests.RegisterAll(Run);
            Stage5Tests.RegisterAll(Run);

            Console.WriteLine($"Summary: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void TestWesternPalette()
        {
            TestAssert.Equal(FaceColor.Yellow, CubeColorPalette.GetSolvedColor(CubeFace.U), "U=Yellow");
            TestAssert.Equal(FaceColor.White, CubeColorPalette.GetSolvedColor(CubeFace.D), "D=White");
            TestAssert.Equal(FaceColor.Green, CubeColorPalette.GetSolvedColor(CubeFace.F), "F=Green");
            TestAssert.Equal(FaceColor.Blue, CubeColorPalette.GetSolvedColor(CubeFace.B), "B=Blue");
            TestAssert.Equal(FaceColor.Orange, CubeColorPalette.GetSolvedColor(CubeFace.R), "R=Orange");
            TestAssert.Equal(FaceColor.Red, CubeColorPalette.GetSolvedColor(CubeFace.L), "L=Red");

            // Chirality check: in Unity LH frame (+X=R, +Y=U, -Z=F), U x F = L (-X).
            Int3 cross = Int3.Cross(CubeColorPalette.GetNormal(CubeFace.U), CubeColorPalette.GetNormal(CubeFace.F));
            TestAssert.Equal(CubeColorPalette.GetNormal(CubeFace.L), cross, "U x F == L in Unity LH frame");

            // CW check looking down onto U: F -> L -> B -> R -> F.
            TestAssert.Equal(Int3.Left, Int3.RotateCw90(Int3.Front, Int3.Up), "U CW: F->L");
            TestAssert.Equal(Int3.Back, Int3.RotateCw90(Int3.Left, Int3.Up), "U CW: L->B");
            TestAssert.Equal(Int3.Right, Int3.RotateCw90(Int3.Back, Int3.Up), "U CW: B->R");
            TestAssert.Equal(Int3.Front, Int3.RotateCw90(Int3.Right, Int3.Up), "U CW: R->F");

            // Concrete U sticker check: F->L, R->F, B->R, L->B.
            CubeState c = CubeState.CreateSolved();
            c.Apply(MoveNotationParser.ParseToken("U"));
            TestAssert.Equal(FaceColor.Green, c.GetColor(new Int3(-1, 1, 0), Int3.Left), "U moves F top edge color to L");
            TestAssert.Equal(FaceColor.Orange, c.GetColor(new Int3(0, 1, -1), Int3.Front), "U moves R top edge color to F");
            TestAssert.Equal(FaceColor.Blue, c.GetColor(new Int3(1, 1, 0), Int3.Right), "U moves B top edge color to R");
            TestAssert.Equal(FaceColor.Red, c.GetColor(new Int3(0, 1, 1), Int3.Back), "U moves L top edge color to B");
        }

        private static void TestMoveAlgebra()
        {
            MoveBase[] allBases = (MoveBase[])Enum.GetValues(typeof(MoveBase));
            CubeState solved = CubeState.CreateSolved();

            foreach (MoveBase b in allBases)
            {
                var cw = new MoveToken(b, 1);
                var ccw = new MoveToken(b, 3);
                var dbl = new MoveToken(b, 2);

                // X^4 == I
                CubeState s = CubeState.CreateSolved();
                for (int i = 0; i < 4; i++)
                {
                    s.Apply(cw);
                    TestAssert.True(s.HasValidColorCounts(), $"{b} step {i} color counts");
                }
                TestAssert.Equal(solved, s, $"{b}^4 == I");

                // X * X' == I and X' * X == I
                s = CubeState.CreateSolved();
                s.Apply(cw);
                s.Apply(ccw);
                TestAssert.Equal(solved, s, $"{b} * {b}' == I");

                s = CubeState.CreateSolved();
                s.Apply(ccw);
                s.Apply(cw);
                TestAssert.Equal(solved, s, $"{b}' * {b} == I");

                // X * X == X2 and X2 * X2 == I
                CubeState s1 = CubeState.CreateSolved();
                s1.Apply(cw);
                s1.Apply(cw);
                CubeState s2 = CubeState.CreateSolved();
                s2.Apply(dbl);
                TestAssert.Equal(s1, s2, $"{b}^2 == {b}2");
                s2.Apply(dbl);
                TestAssert.Equal(solved, s2, $"{b}2 * {b}2 == I");
            }

            // Opposite faces commute.
            (string a, string b)[] pairs = { ("U", "D"), ("F", "B"), ("R", "L") };
            foreach (var p in pairs)
            {
                CubeState ab = CubeState.CreateSolved();
                ab.ApplySequence($"{p.a} {p.b}");
                CubeState ba = CubeState.CreateSolved();
                ba.ApplySequence($"{p.b} {p.a}");
                TestAssert.Equal(ab, ba, $"{p.a} and {p.b} commute");
            }

            // Wide r == L x and M == L' R x' (check M moves F->D->B->U).
            CubeState rWide = CubeState.CreateSolved();
            rWide.ApplySequence("r");
            CubeState lx = CubeState.CreateSolved();
            lx.ApplySequence("L x");
            TestAssert.Equal(rWide, lx, "r == L x");

            CubeState mSlice = CubeState.CreateSolved();
            mSlice.ApplySequence("M");
            CubeState mEquiv = CubeState.CreateSolved();
            mEquiv.ApplySequence("R L' x'");
            TestAssert.Equal(mSlice, mEquiv, "M == R L' x'");
        }

        private static void TestKnownOrders()
        {
            AssertOrder("R U R' U'", 6, "Sexy move");
            AssertOrder("R U", 105, "R U");
            AssertOrder("R U R' U R U2 R'", 6, "Sune");
            AssertOrder("R U R' U' R' F R2 U' R' U' R U R' F'", 2, "T-Perm");
        }

        private static void AssertOrder(string alg, int expectedOrder, string label)
        {
            List<MoveToken> tokens = MoveNotationParser.ParseSequence(alg);
            CubeState solved = CubeState.CreateSolved();
            CubeState s = CubeState.CreateSolved();

            for (int i = 1; i <= expectedOrder; i++)
            {
                s.ApplySequence(tokens);
                if (i < expectedOrder)
                {
                    TestAssert.False(s.Equals(solved), $"{label} returned to solved early at {i}");
                }
            }
            TestAssert.Equal(solved, s, $"{label} order {expectedOrder}");
        }

        private static void TestCenterRelativeSolved()
        {
            string[] rotations = { "x", "y", "z", "x y", "y2 z'", "x' z2 y" };
            foreach (string r in rotations)
            {
                CubeState s = CubeState.CreateSolved();
                s.ApplySequence(r);
                TestAssert.True(s.IsCubeSolved(), $"IsCubeSolved after {r}");
                s.Apply(MoveNotationParser.ParseToken("R"));
                TestAssert.False(s.IsCubeSolved(), $"Not solved after {r} R");
            }
        }

        private static void TestValidNotation()
        {
            string[] valid =
            {
                "U", "U'", "U2", "D", "D'", "D2", "F", "F'", "F2",
                "B", "B'", "B2", "R", "R'", "R2", "L", "L'", "L2",
                "M", "M'", "M2", "E", "E'", "E2", "S", "S'", "S2",
                "r", "r'", "r2", "l", "l'", "l2", "u", "u'", "u2",
                "d", "d'", "d2", "f", "f'", "f2", "b", "b'", "b2",
                "Rw", "Rw'", "Rw2", "Lw", "Uw", "Dw", "Fw", "Bw",
                "x", "x'", "x2", "y", "y'", "y2", "z", "z'", "z2"
            };

            foreach (string raw in valid)
            {
                TestAssert.True(MoveNotationParser.TryParseToken(raw, out MoveToken tok), $"Valid token: {raw}");
                TestAssert.True(tok.QuarterTurns >= 1 && tok.QuarterTurns <= 3, $"QuarterTurns range: {raw}");
            }

            // Rw normalizes to r.
            TestAssert.Equal(
                MoveNotationParser.ParseToken("r"),
                MoveNotationParser.ParseToken("Rw"),
                "Rw == r");
            TestAssert.Equal(
                MoveNotationParser.ParseToken("u'"),
                MoveNotationParser.ParseToken("Uw'"),
                "Uw' == u'");
        }

        private static void TestInvalidNotation()
        {
            string[] invalid =
            {
                null, "", " ", "R ", " R", "R3", "R''", "R2'", "M2'", "Rw'2",
                "RR", "rw", "xw", "Mw", "R\n", "R\0", "Q", "2R", "'R", "r''"
            };

            foreach (string raw in invalid)
            {
                TestAssert.False(MoveNotationParser.TryParseToken(raw, out _), $"Should reject token: '{raw}'");
            }
        }

        private static void TestOuter18Moves()
        {
            TestAssert.Equal(18, MoveDefinitions.Outer18Moves.Length, "Outer18Moves count");
            var seen = new HashSet<MoveToken>();
            foreach (MoveToken m in MoveDefinitions.Outer18Moves)
            {
                TestAssert.Equal(MoveKind.Outer, MoveDefinitions.GetSpec(m.Base).Kind, $"{m} is Outer");
                TestAssert.True(seen.Add(m), $"Unique outer move: {m}");
            }
        }
    }
}
