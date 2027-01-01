using System;
using System.Collections.Generic;
using System.Text;

namespace RubiksCubeTrainer.Core
{
    public readonly struct FaceletKey : IEquatable<FaceletKey>
    {
        public readonly Int3 Position;
        public readonly Int3 Normal;

        public FaceletKey(Int3 position, Int3 normal)
        {
            Position = position;
            Normal = normal;
        }

        public bool Equals(FaceletKey other) => Position == other.Position && Normal == other.Normal;
        public override bool Equals(object obj) => obj is FaceletKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Position, Normal);
    }

    /// <summary>
    /// Authoritative 54-facelet representation of a 3x3 Rubik's Cube.
    /// Derived algebraically from (cubie position, outward normal) with zero hand-typed
    /// permutation tables. Uses Unity's left-handed frame directly so Core math and 3D
    /// pivot rotations obey the identical theorem.
    /// </summary>
    public sealed class CubeState : IEquatable<CubeState>
    {
        public const int FaceletCount = 54;

        public static readonly FaceletKey[] Keys;
        private static readonly Dictionary<FaceletKey, int> KeyToIndex;

        static CubeState()
        {
            var keys = new List<FaceletKey>(FaceletCount);
            var map = new Dictionary<FaceletKey, int>(FaceletCount);

            foreach (CubeFace face in CubeColorPalette.AllFaces)
            {
                Int3 normal = CubeColorPalette.GetNormal(face);
                for (int x = -1; x <= 1; x++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        for (int z = -1; z <= 1; z++)
                        {
                            var pos = new Int3(x, y, z);
                            if (Int3.Dot(pos, normal) == 1)
                            {
                                var key = new FaceletKey(pos, normal);
                                map[key] = keys.Count;
                                keys.Add(key);
                            }
                        }
                    }
                }
            }

            if (keys.Count != FaceletCount)
            {
                throw new InvalidOperationException($"Expected {FaceletCount} facelets, built {keys.Count}.");
            }

            Keys = keys.ToArray();
            KeyToIndex = map;
        }

        private readonly FaceColor[] _colors = new FaceColor[FaceletCount];
        private readonly FaceColor[] _scratch = new FaceColor[FaceletCount];

        public CubeState()
        {
            ResetToSolved();
        }

        private CubeState(FaceColor[] source)
        {
            Array.Copy(source, _colors, FaceletCount);
        }

        public static CubeState CreateSolved() => new CubeState();

        public static int GetIndex(Int3 position, Int3 normal)
        {
            var key = new FaceletKey(position, normal);
            if (!KeyToIndex.TryGetValue(key, out int idx))
            {
                throw new ArgumentException($"Invalid facelet ({position}, {normal}).");
            }
            return idx;
        }

        public static bool TryGetIndex(Int3 position, Int3 normal, out int index)
        {
            return KeyToIndex.TryGetValue(new FaceletKey(position, normal), out index);
        }

        public void ResetToSolved()
        {
            for (int i = 0; i < FaceletCount; i++)
            {
                CubeFace face = CubeColorPalette.NormalToFace(Keys[i].Normal);
                _colors[i] = CubeColorPalette.GetSolvedColor(face);
            }
        }

        public CubeState Clone() => new CubeState(_colors);

        public FaceColor GetColor(int index) => _colors[index];

        public FaceColor GetColor(Int3 position, Int3 normal) => _colors[GetIndex(position, normal)];

        public FaceColor GetColor(Int3 position, CubeFace face) =>
            _colors[GetIndex(position, CubeColorPalette.GetNormal(face))];

        public FaceColor GetCenterColor(CubeFace face)
        {
            Int3 n = CubeColorPalette.GetNormal(face);
            return GetColor(n, n);
        }

        public FaceColor[] CopyColors()
        {
            var copy = new FaceColor[FaceletCount];
            Array.Copy(_colors, copy, FaceletCount);
            return copy;
        }

        public void Apply(MoveToken move)
        {
            MoveSpec spec = MoveDefinitions.GetSpec(move.Base);
            Array.Copy(_colors, _scratch, FaceletCount);

            for (int i = 0; i < FaceletCount; i++)
            {
                FaceletKey src = Keys[i];
                if (!spec.AffectsCubie(src.Position))
                {
                    continue;
                }

                Int3 dstPos = Int3.RotateQuarterTurns(src.Position, spec.Axis, move.QuarterTurns);
                Int3 dstNormal = Int3.RotateQuarterTurns(src.Normal, spec.Axis, move.QuarterTurns);
                int dstIndex = KeyToIndex[new FaceletKey(dstPos, dstNormal)];
                _scratch[dstIndex] = _colors[i];
            }

            Array.Copy(_scratch, _colors, FaceletCount);
        }

        public void ApplySequence(IReadOnlyList<MoveToken> moves)
        {
            if (moves == null)
            {
                return;
            }
            for (int i = 0; i < moves.Count; i++)
            {
                Apply(moves[i]);
            }
        }

        public void ApplySequence(string notation)
        {
            List<MoveToken> moves = MoveNotationParser.ParseSequence(notation);
            ApplySequence(moves);
        }

        /// <summary>
        /// Center-relative solved predicate: invariant under x/y/z cube rotations and M/E/S slices.
        /// </summary>
        public bool IsCubeSolved()
        {
            foreach (CubeFace face in CubeColorPalette.AllFaces)
            {
                FaceColor center = GetCenterColor(face);
                Int3 normal = CubeColorPalette.GetNormal(face);
                for (int i = 0; i < FaceletCount; i++)
                {
                    if (Keys[i].Normal == normal && _colors[i] != center)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// Checks exact sticker color counts (9 per color) to prove bijectivity invariant.
        /// </summary>
        public bool HasValidColorCounts()
        {
            int[] counts = new int[6];
            for (int i = 0; i < FaceletCount; i++)
            {
                counts[(int)_colors[i]]++;
            }
            for (int i = 0; i < 6; i++)
            {
                if (counts[i] != 9)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Returns a deterministic 54-char signature for uniqueness and hashing tests.
        /// </summary>
        public string ToSignature()
        {
            var sb = new StringBuilder(FaceletCount);
            for (int i = 0; i < FaceletCount; i++)
            {
                sb.Append((int)_colors[i]);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Returns the 2- or 3-color unordered cubie identity string matching solved color positions.
        /// </summary>
        public bool CubieColorsMatchHome(Int3 pos)
        {
            foreach (CubeFace face in CubeColorPalette.AllFaces)
            {
                Int3 normal = CubeColorPalette.GetNormal(face);
                if (Int3.Dot(pos, normal) == 1)
                {
                    if (GetColor(pos, normal) != GetCenterColor(face))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// True when the cubie at pos holds the exact same set of sticker colors as the home slot
        /// defined by the adjacent face centers (position correct, orientation may differ).
        /// </summary>
        public bool CubieOccupiesHomeSlot(Int3 pos)
        {
            var actual = new List<FaceColor>(3);
            var home = new List<FaceColor>(3);

            foreach (CubeFace face in CubeColorPalette.AllFaces)
            {
                Int3 normal = CubeColorPalette.GetNormal(face);
                if (Int3.Dot(pos, normal) == 1)
                {
                    actual.Add(GetColor(pos, normal));
                    home.Add(GetCenterColor(face));
                }
            }

            actual.Sort();
            home.Sort();
            if (actual.Count != home.Count)
            {
                return false;
            }
            for (int i = 0; i < actual.Count; i++)
            {
                if (actual[i] != home[i])
                {
                    return false;
                }
            }
            return true;
        }

        public bool Equals(CubeState other)
        {
            if (ReferenceEquals(other, null)) return false;
            if (ReferenceEquals(this, other)) return true;
            for (int i = 0; i < FaceletCount; i++)
            {
                if (_colors[i] != other._colors[i])
                {
                    return false;
                }
            }
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as CubeState);

        public override int GetHashCode()
        {
            var hc = new HashCode();
            for (int i = 0; i < FaceletCount; i++)
            {
                hc.Add((int)_colors[i]);
            }
            return hc.ToHashCode();
        }
    }
}
