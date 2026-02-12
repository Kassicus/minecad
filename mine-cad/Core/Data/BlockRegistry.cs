using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace MineCad.Core.Data;

/// <summary>
/// Loads and provides lookup for block type definitions. Pure C#.
/// </summary>
public class BlockRegistry
{
    private readonly Dictionary<int, BlockType> _byId = new();
    private readonly Dictionary<string, BlockType> _byName = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<BlockType> AllTypes => _byId.Values;

    public BlockType? GetById(int id)
        => _byId.TryGetValue(id, out var bt) ? bt : null;

    public BlockType? GetByName(string name)
        => _byName.TryGetValue(name, out var bt) ? bt : null;

    public IEnumerable<BlockType> GetByCategory(string category)
        => _byId.Values.Where(bt => bt.Category.Equals(category, StringComparison.OrdinalIgnoreCase));

    public IEnumerable<string> GetCategories()
        => _byId.Values.Select(bt => bt.Category).Distinct(StringComparer.OrdinalIgnoreCase);

    public void Register(BlockType blockType)
    {
        _byId[blockType.Id] = blockType;
        _byName[blockType.Name] = blockType;
    }

    /// <summary>
    /// Loads block definitions from a JSON string.
    /// </summary>
    public void LoadFromJson(string json)
    {
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var defs = JsonSerializer.Deserialize<BlockDefinition[]>(json, options);
        if (defs is null)
            return;

        foreach (var def in defs)
        {
            if (!Enum.TryParse<HatchPatternId>(def.HatchPattern, true, out var hatch))
                hatch = HatchPatternId.SolidFill;

            var blockType = new BlockType(
                def.Id,
                def.Name,
                def.Category,
                hatch,
                def.BlueprintColor,
                def.IsTransparent);

            Register(blockType);
        }
    }

    /// <summary>
    /// Loads block definitions from a JSON file path.
    /// </summary>
    public void LoadFromFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        LoadFromJson(json);
    }

    /// <summary>JSON deserialization DTO.</summary>
    private class BlockDefinition
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public string HatchPattern { get; set; } = "SolidFill";
        public string BlueprintColor { get; set; } = "#4A90D9";
        public bool IsTransparent { get; set; }
    }
}
