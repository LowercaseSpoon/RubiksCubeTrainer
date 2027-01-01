using System;

namespace RubiksCubeTrainer.Core
{
    /// <summary>
    /// Integer 3D vector in Unity's left-handed coordinate frame:
    /// +X = Right (R), +Y = Up (U), -Z = Front (F), +Z = Back (B), -X = Left (L), -Y = Down (D).
    /// Zero UnityEngine dependency so Core compiles standalone under .NET 8.
    /// </summary>
    [Serializable]
    public readonly struct Int3 : IEquatable<Int3>
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Z;

        public static readonly Int3 Zero = new Int3(0, 0, 0);
        public static readonly Int3 Right = new Int3(1, 0, 0);
        public static readonly Int3 Left = new Int3(-1, 0, 0);
        public static readonly Int3 Up = new Int3(0, 1, 0);
        public static readonly Int3 Down = new Int3(0, -1, 0);
        public static readonly Int3 Front = new Int3(0, 0, -1);
        public static readonly Int3 Back = new Int3(0, 0, 1);

        public Int3(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Int3 operator +(Int3 a, Int3 b) => new Int3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Int3 operator -(Int3 a, Int3 b) => new Int3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Int3 operator -(Int3 a) => new Int3(-a.X, -a.Y, -a.Z);
        public static Int3 operator *(Int3 a, int s) => new Int3(a.X * s, a.Y * s, a.Z * s);
        public static Int3 operator *(int s, Int3 a) => new Int3(a.X * s, a.Y * s, a.Z * s);
        public static bool operator ==(Int3 a, Int3 b) => a.Equals(b);
        public static bool operator !=(Int3 a, Int3 b) => !a.Equals(b);

        public static int Dot(Int3 a, Int3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Int3 Cross(Int3 a, Int3 b) => new Int3(
            a.Y * b.Z - a.Z * b.Y,
            a.Z * b.X - a.X * b.Z,
            a.X * b.Y - a.Y * b.X
        );

        /// <summary>
        /// Rotates vector v clockwise by 90 degrees when looking from outside along -axis
        /// onto the face whose outward normal is unit axis.
        /// Matches UnityEngine.Quaternion.AngleAxis(+90f, axis) * v in Unity's left-handed frame.
        /// </summary>
        public static Int3 RotateCw90(Int3 v, Int3 unitAxis)
        {
            int d = Dot(unitAxis, v);
            Int3 parallel = unitAxis * d;
            Int3 cross = Cross(unitAxis, v);
            return parallel + cross;
        }

        /// <summary>
        /// Rotates vector v by quarterTurns * 90 degrees clockwise around unitAxis.
        /// Positive quarterTurns: 1 = CW 90, 2 = 180, 3 (or -1) = CCW 90.
        /// </summary>
        public static Int3 RotateQuarterTurns(Int3 v, Int3 unitAxis, int quarterTurns)
        {
            int steps = ((quarterTurns % 4) + 4) % 4;
            Int3 result = v;
            for (int i = 0; i < steps; i++)
            {
                result = RotateCw90(result, unitAxis);
            }
            return result;
        }

        public int ManhattanLength() => Math.Abs(X) + Math.Abs(Y) + Math.Abs(Z);

        public bool Equals(Int3 other) => X == other.X && Y == other.Y && Z == other.Z;
        public override bool Equals(object obj) => obj is Int3 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y, Z);
        public override string ToString() => $"({X},{Y},{Z})";
    }
}
