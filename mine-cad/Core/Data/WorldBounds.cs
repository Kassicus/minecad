namespace MineCad.Core.Data;

/// <summary>
/// Defines the valid coordinate range for a voxel world.
/// </summary>
public class WorldBounds
{
    public int MinX { get; }
    public int MaxX { get; }
    public int MinY { get; }
    public int MaxY { get; }
    public int MinZ { get; }
    public int MaxZ { get; }

    public int SizeX => MaxX - MinX + 1;
    public int SizeY => MaxY - MinY + 1;
    public int SizeZ => MaxZ - MinZ + 1;

    public WorldBounds(int minX, int maxX, int minY, int maxY, int minZ, int maxZ)
    {
        MinX = minX;
        MaxX = maxX;
        MinY = minY;
        MaxY = maxY;
        MinZ = minZ;
        MaxZ = maxZ;
    }

    public bool Contains(Vector3I pos)
        => pos.X >= MinX && pos.X <= MaxX
        && pos.Y >= MinY && pos.Y <= MaxY
        && pos.Z >= MinZ && pos.Z <= MaxZ;

    /// <summary>Default 128x128x128 build volume centered at origin, Y from -64 to 63.</summary>
    public static WorldBounds Default => new(-64, 63, -64, 63, -64, 63);

    /// <summary>Maximum 256x256x256 build volume.</summary>
    public static WorldBounds Maximum => new(-128, 127, -64, 191, -128, 127);
}
