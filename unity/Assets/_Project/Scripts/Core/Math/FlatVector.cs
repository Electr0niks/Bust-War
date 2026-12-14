using System;

namespace BustWars.Core.Math
{
    /// <summary>
    /// Horizontal vector on the ground plane (Unity X and Z axes).
    /// Kept engine-free so the core rules run and test outside Unity.
    /// </summary>
    public readonly struct FlatVector : IEquatable<FlatVector>
    {
        public static readonly FlatVector Zero = new FlatVector(0f, 0f);

        public readonly float X;
        public readonly float Z;

        public FlatVector(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float Magnitude => MathF.Sqrt(X * X + Z * Z);

        public FlatVector Normalized
        {
            get
            {
                float m = Magnitude;
                return m > 1e-6f ? new FlatVector(X / m, Z / m) : Zero;
            }
        }

        public static float Dot(FlatVector a, FlatVector b) => a.X * b.X + a.Z * b.Z;

        public static FlatVector operator +(FlatVector a, FlatVector b) => new FlatVector(a.X + b.X, a.Z + b.Z);
        public static FlatVector operator -(FlatVector a, FlatVector b) => new FlatVector(a.X - b.X, a.Z - b.Z);
        public static FlatVector operator *(FlatVector a, float s) => new FlatVector(a.X * s, a.Z * s);

        public bool Equals(FlatVector other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is FlatVector other && Equals(other);
        public override int GetHashCode() => (X, Z).GetHashCode();
        public override string ToString() => $"({X:0.###}, {Z:0.###})";
    }
}
