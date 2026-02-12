using System;

namespace MineCad.Core.Data;

/// <summary>
/// Integer 3D vector for block positions. Pure C# — no Godot dependency.
/// </summary>
public readonly struct Vector3I : IEquatable<Vector3I>
{
    public int X { get; }
    public int Y { get; }
    public int Z { get; }

    public Vector3I(int x, int y, int z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public bool Equals(Vector3I other)
        => X == other.X && Y == other.Y && Z == other.Z;

    public override bool Equals(object? obj)
        => obj is Vector3I other && Equals(other);

    public override int GetHashCode()
        => HashCode.Combine(X, Y, Z);

    public static bool operator ==(Vector3I left, Vector3I right) => left.Equals(right);
    public static bool operator !=(Vector3I left, Vector3I right) => !left.Equals(right);

    public static Vector3I operator +(Vector3I a, Vector3I b)
        => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static Vector3I operator -(Vector3I a, Vector3I b)
        => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public override string ToString() => $"({X}, {Y}, {Z})";
}
