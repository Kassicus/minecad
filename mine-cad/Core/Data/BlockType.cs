namespace MineCad.Core.Data;

/// <summary>
/// Definition of a block type — name, category, visual properties.
/// Immutable once loaded from the registry.
/// </summary>
public class BlockType
{
    public int Id { get; }
    public string Name { get; }
    public string Category { get; }
    public HatchPatternId HatchPattern { get; }

    /// <summary>Blueprint color as a hex string (e.g. "#4A90D9").</summary>
    public string BlueprintColor { get; }

    /// <summary>Whether this block is transparent (glass, etc.).</summary>
    public bool IsTransparent { get; }

    public BlockType(int id, string name, string category, HatchPatternId hatchPattern,
        string blueprintColor, bool isTransparent = false)
    {
        Id = id;
        Name = name;
        Category = category;
        HatchPattern = hatchPattern;
        BlueprintColor = blueprintColor;
        IsTransparent = isTransparent;
    }
}
