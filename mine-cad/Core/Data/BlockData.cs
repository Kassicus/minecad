using System;

namespace MineCad.Core.Data;

/// <summary>
/// Immutable data stored per occupied cell in the voxel world.
/// </summary>
public readonly struct BlockData : IEquatable<BlockData>
{
    public int TypeId { get; }
    public byte Orientation { get; } // 0-5 face direction, for later phases

    public BlockData(int typeId, byte orientation = 0)
    {
        TypeId = typeId;
        Orientation = orientation;
    }

    public bool Equals(BlockData other)
        => TypeId == other.TypeId && Orientation == other.Orientation;

    public override bool Equals(object? obj)
        => obj is BlockData other && Equals(other);

    public override int GetHashCode()
        => HashCode.Combine(TypeId, Orientation);

    public static bool operator ==(BlockData left, BlockData right) => left.Equals(right);
    public static bool operator !=(BlockData left, BlockData right) => !left.Equals(right);

    public override string ToString() => $"Block(Type={TypeId}, Orient={Orientation})";
}
