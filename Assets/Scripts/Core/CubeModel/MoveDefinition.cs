using System;
using System.Collections.Generic;

namespace RubiksCubeTrainer.Core
{
    public enum MoveKind
    {
        Outer = 0,
        Slice = 1,
        Wide = 2,
        Rotation = 3
    }

    public enum MoveBase
    {
        U, D, F, B, R, L,
        M, E, S,
        u, d, f, b, r, l,
        x, y, z
    }

    /// <summary>
    /// Represents a single Singmaster/WCA move token.
    /// QuarterTurns: 1 = CW 90, 2 = 180, 3 = CCW 90 (prime).
    /// </summary>
    [Serializable]
    public readonly struct MoveToken : IEquatable<MoveToken>
    {
        public readonly MoveBase Base;
        public readonly int QuarterTurns;

        public MoveToken(MoveBase moveBase, int quarterTurns)
        {
            Base = moveBase;
            int normalized = ((quarterTurns % 4) + 4) % 4;
            if (normalized == 0)
            {
                throw new ArgumentException("QuarterTurns cannot be 0 (identity).", nameof(quarterTurns));
            }
            QuarterTurns = normalized;
        }

        public MoveToken Inverse()
        {
            int inv = (4 - QuarterTurns) % 4;
            return new MoveToken(Base, inv);
        }

        public bool IsPrime => QuarterTurns == 3;
        public bool IsDouble => QuarterTurns == 2;

        public string ToNotation()
        {
            string baseStr = Base.ToString();
            if (QuarterTurns == 2) return baseStr + "2";
            if (QuarterTurns == 3) return baseStr + "'";
            return baseStr;
        }

        public bool Equals(MoveToken other) => Base == other.Base && QuarterTurns == other.QuarterTurns;
        public override bool Equals(object obj) => obj is MoveToken other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((int)Base, QuarterTurns);
        public static bool operator ==(MoveToken a, MoveToken b) => a.Equals(b);
        public static bool operator !=(MoveToken a, MoveToken b) => !a.Equals(b);
        public override string ToString() => ToNotation();
    }

    /// <summary>
    /// Single source of truth defining rotation axis, affected layer predicate,
    /// and move kind for every supported cube move. Used identically by Core
    /// algebra, Unity pivot animation, and 3D turn arrows.
    /// </summary>
    public readonly struct MoveSpec
    {
        public readonly MoveBase Base;
        public readonly MoveKind Kind;
        public readonly Int3 Axis;
        public readonly int MinLayer;
        public readonly int MaxLayer;

        public MoveSpec(MoveBase moveBase, MoveKind kind, Int3 axis, int minLayer, int maxLayer)
        {
            Base = moveBase;
            Kind = kind;
            Axis = axis;
            MinLayer = minLayer;
            MaxLayer = maxLayer;
        }

        public bool AffectsCubie(Int3 pos)
        {
            int coord = Int3.Dot(pos, Axis);
            return coord >= MinLayer && coord <= MaxLayer;
        }
    }

    public static class MoveDefinitions
    {
        public static readonly MoveToken[] Outer18Moves = BuildOuter18Moves();

        private static MoveToken[] BuildOuter18Moves()
        {
            MoveBase[] faces = { MoveBase.U, MoveBase.D, MoveBase.R, MoveBase.L, MoveBase.F, MoveBase.B };
            var list = new List<MoveToken>(18);
            foreach (MoveBase f in faces)
            {
                list.Add(new MoveToken(f, 1));
                list.Add(new MoveToken(f, 3));
                list.Add(new MoveToken(f, 2));
            }
            return list.ToArray();
        }

        public static MoveSpec GetSpec(MoveBase moveBase)
        {
            switch (moveBase)
            {
                // Outer faces (single layer at dot(pos, axis) == 1)
                case MoveBase.U: return new MoveSpec(MoveBase.U, MoveKind.Outer, Int3.Up, 1, 1);
                case MoveBase.D: return new MoveSpec(MoveBase.D, MoveKind.Outer, Int3.Down, 1, 1);
                case MoveBase.F: return new MoveSpec(MoveBase.F, MoveKind.Outer, Int3.Front, 1, 1);
                case MoveBase.B: return new MoveSpec(MoveBase.B, MoveKind.Outer, Int3.Back, 1, 1);
                case MoveBase.R: return new MoveSpec(MoveBase.R, MoveKind.Outer, Int3.Right, 1, 1);
                case MoveBase.L: return new MoveSpec(MoveBase.L, MoveKind.Outer, Int3.Left, 1, 1);

                // Slice moves: M follows L, E follows D, S follows F
                case MoveBase.M: return new MoveSpec(MoveBase.M, MoveKind.Slice, Int3.Left, 0, 0);
                case MoveBase.E: return new MoveSpec(MoveBase.E, MoveKind.Slice, Int3.Down, 0, 0);
                case MoveBase.S: return new MoveSpec(MoveBase.S, MoveKind.Slice, Int3.Front, 0, 0);

                // Wide moves (two layers: outer + middle)
                case MoveBase.u: return new MoveSpec(MoveBase.u, MoveKind.Wide, Int3.Up, 0, 1);
                case MoveBase.d: return new MoveSpec(MoveBase.d, MoveKind.Wide, Int3.Down, 0, 1);
                case MoveBase.f: return new MoveSpec(MoveBase.f, MoveKind.Wide, Int3.Front, 0, 1);
                case MoveBase.b: return new MoveSpec(MoveBase.b, MoveKind.Wide, Int3.Back, 0, 1);
                case MoveBase.r: return new MoveSpec(MoveBase.r, MoveKind.Wide, Int3.Right, 0, 1);
                case MoveBase.l: return new MoveSpec(MoveBase.l, MoveKind.Wide, Int3.Left, 0, 1);

                // Whole-cube rotations: x follows R, y follows U, z follows F
                case MoveBase.x: return new MoveSpec(MoveBase.x, MoveKind.Rotation, Int3.Right, -1, 1);
                case MoveBase.y: return new MoveSpec(MoveBase.y, MoveKind.Rotation, Int3.Up, -1, 1);
                case MoveBase.z: return new MoveSpec(MoveBase.z, MoveKind.Rotation, Int3.Front, -1, 1);

                default: throw new ArgumentOutOfRangeException(nameof(moveBase), moveBase, null);
            }
        }

        public static string GetExtraControlGroup(MoveBase moveBase)
        {
            switch (moveBase)
            {
                case MoveBase.M: return "M";
                case MoveBase.E: return "E";
                case MoveBase.S: return "S";
                case MoveBase.r: return "r";
                case MoveBase.l: return "l";
                case MoveBase.u: return "u";
                case MoveBase.d: return "d";
                case MoveBase.f: return "f";
                case MoveBase.b: return "b";
                case MoveBase.x: return "x";
                case MoveBase.y: return "y";
                case MoveBase.z: return "z";
                default: return string.Empty;
            }
        }

        public static MoveBase[] GetButtonsForGroup(string group)
        {
            switch (group)
            {
                case "M": return new[] { MoveBase.M };
                case "E": return new[] { MoveBase.E };
                case "S": return new[] { MoveBase.S };
                case "r": return new[] { MoveBase.r };
                case "l": return new[] { MoveBase.l };
                case "u": return new[] { MoveBase.u };
                case "d": return new[] { MoveBase.d };
                case "f": return new[] { MoveBase.f };
                case "b": return new[] { MoveBase.b };
                case "x": return new[] { MoveBase.x };
                case "y": return new[] { MoveBase.y };
                case "z": return new[] { MoveBase.z };
                default: return Array.Empty<MoveBase>();
            }
        }

        public static bool IsSameAxis(MoveBase a, MoveBase b)
        {
            Int3 axA = GetSpec(a).Axis;
            Int3 axB = GetSpec(b).Axis;
            return axA == axB || axA == -axB;
        }
    }

    public static class MoveNotationParser
    {
        public static bool TryParseToken(string raw, out MoveToken token)
        {
            token = default;
            if (string.IsNullOrEmpty(raw))
            {
                return false;
            }

            // Reject leading/trailing whitespace or control characters in single-token parse.
            for (int i = 0; i < raw.Length; i++)
            {
                if (char.IsControl(raw[i]) || char.IsWhiteSpace(raw[i]))
                {
                    return false;
                }
            }

            int idx = 0;
            char first = raw[idx++];
            MoveBase moveBase;
            bool isUpperOuter = first == 'U' || first == 'D' || first == 'F' ||
                                first == 'B' || first == 'R' || first == 'L';

            bool hasWideSuffix = idx < raw.Length && raw[idx] == 'w';
            if (hasWideSuffix)
            {
                if (!isUpperOuter)
                {
                    return false;
                }
                idx++;
                moveBase = UpperToWide(first);
            }
            else
            {
                if (!TryCharToMoveBase(first, out moveBase))
                {
                    return false;
                }
            }

            int quarterTurns = 1;
            if (idx < raw.Length)
            {
                char mod = raw[idx++];
                if (mod == '2')
                {
                    quarterTurns = 2;
                }
                else if (mod == '\'')
                {
                    quarterTurns = 3;
                }
                else
                {
                    return false;
                }
            }

            // Reject any trailing characters (e.g. R2', R'', Rw'2, R3).
            if (idx != raw.Length)
            {
                return false;
            }

            token = new MoveToken(moveBase, quarterTurns);
            return true;
        }

        public static MoveToken ParseToken(string raw)
        {
            if (!TryParseToken(raw, out MoveToken token))
            {
                throw new FormatException($"Invalid cube move token: '{raw}'");
            }
            return token;
        }

        public static bool TryParseSequence(string sequence, out List<MoveToken> tokens, out string error)
        {
            tokens = new List<MoveToken>();
            error = string.Empty;

            if (sequence == null)
            {
                error = "Move sequence is null.";
                return false;
            }

            for (int i = 0; i < sequence.Length; i++)
            {
                char c = sequence[i];
                if (char.IsControl(c) && c != '\t' && c != '\r' && c != '\n')
                {
                    error = $"Move sequence contains control character at index {i}.";
                    return false;
                }
            }

            string trimmed = sequence.Trim();
            if (trimmed.Length == 0)
            {
                return true;
            }

            string[] parts = trimmed.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (!TryParseToken(parts[i], out MoveToken token))
                {
                    error = $"Invalid move token '{parts[i]}' at index {i}.";
                    tokens.Clear();
                    return false;
                }
                tokens.Add(token);
            }

            return true;
        }

        public static List<MoveToken> ParseSequence(string sequence)
        {
            if (!TryParseSequence(sequence, out List<MoveToken> tokens, out string error))
            {
                throw new FormatException(error);
            }
            return tokens;
        }

        public static string FormatSequence(IReadOnlyList<MoveToken> tokens)
        {
            if (tokens == null || tokens.Count == 0)
            {
                return string.Empty;
            }

            var parts = new string[tokens.Count];
            for (int i = 0; i < tokens.Count; i++)
            {
                parts[i] = tokens[i].ToNotation();
            }
            return string.Join(" ", parts);
        }

        public static List<MoveToken> InvertSequence(IReadOnlyList<MoveToken> tokens)
        {
            var result = new List<MoveToken>(tokens?.Count ?? 0);
            if (tokens == null)
            {
                return result;
            }

            for (int i = tokens.Count - 1; i >= 0; i--)
            {
                result.Add(tokens[i].Inverse());
            }
            return result;
        }

        private static MoveBase UpperToWide(char c)
        {
            switch (c)
            {
                case 'U': return MoveBase.u;
                case 'D': return MoveBase.d;
                case 'F': return MoveBase.f;
                case 'B': return MoveBase.b;
                case 'R': return MoveBase.r;
                case 'L': return MoveBase.l;
                default: throw new ArgumentOutOfRangeException(nameof(c), c, null);
            }
        }

        private static bool TryCharToMoveBase(char c, out MoveBase moveBase)
        {
            switch (c)
            {
                case 'U': moveBase = MoveBase.U; return true;
                case 'D': moveBase = MoveBase.D; return true;
                case 'F': moveBase = MoveBase.F; return true;
                case 'B': moveBase = MoveBase.B; return true;
                case 'R': moveBase = MoveBase.R; return true;
                case 'L': moveBase = MoveBase.L; return true;
                case 'M': moveBase = MoveBase.M; return true;
                case 'E': moveBase = MoveBase.E; return true;
                case 'S': moveBase = MoveBase.S; return true;
                case 'u': moveBase = MoveBase.u; return true;
                case 'd': moveBase = MoveBase.d; return true;
                case 'f': moveBase = MoveBase.f; return true;
                case 'b': moveBase = MoveBase.b; return true;
                case 'r': moveBase = MoveBase.r; return true;
                case 'l': moveBase = MoveBase.l; return true;
                case 'x': moveBase = MoveBase.x; return true;
                case 'y': moveBase = MoveBase.y; return true;
                case 'z': moveBase = MoveBase.z; return true;
                default: moveBase = default; return false;
            }
        }
    }
}
