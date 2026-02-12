using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using MineCad.Core.Data;

namespace MineCad.Core.Project;

/// <summary>
/// Serializes/deserializes project data to/from JSON (.mcadproj).
/// </summary>
public static class ProjectSerializer
{
    public const string FileExtension = ".mcadproj";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string Serialize(VoxelWorld world, ProjectState state)
    {
        var blocks = world.GetAllBlocks()
            .Select(b => new BlockEntry
            {
                X = b.Pos.X,
                Y = b.Pos.Y,
                Z = b.Pos.Z,
                TypeId = b.Block.TypeId,
                Orientation = b.Block.Orientation
            })
            .ToList();

        var bounds = state.Settings.WorldBounds;
        var doc = new ProjectDocument
        {
            Version = 1,
            Name = state.Name,
            CreatedAt = state.CreatedAt.ToString("o"),
            ModifiedAt = DateTime.Now.ToString("o"),
            Settings = new SettingsDto
            {
                WorldBounds = new BoundsDto
                {
                    MinX = bounds.MinX,
                    MaxX = bounds.MaxX,
                    MinY = bounds.MinY,
                    MaxY = bounds.MaxY,
                    MinZ = bounds.MinZ,
                    MaxZ = bounds.MaxZ
                }
            },
            Blocks = blocks
        };

        return JsonSerializer.Serialize(doc, Options);
    }

    public static bool Deserialize(string json, VoxelWorld world, ProjectState state, BlockRegistry registry)
    {
        ProjectDocument? doc;
        try
        {
            doc = JsonSerializer.Deserialize<ProjectDocument>(json, Options);
        }
        catch (JsonException)
        {
            return false;
        }

        if (doc is null || doc.Version < 1)
            return false;

        world.Clear();

        if (doc.Settings?.WorldBounds is { } b)
        {
            state.Settings = new ProjectSettings
            {
                WorldBounds = new WorldBounds(b.MinX, b.MaxX, b.MinY, b.MaxY, b.MinZ, b.MaxZ)
            };
        }

        state.Name = doc.Name ?? "Untitled";

        if (DateTime.TryParse(doc.CreatedAt, out var created))
            state.CreatedAt = created;
        if (DateTime.TryParse(doc.ModifiedAt, out var modified))
            state.ModifiedAt = modified;

        if (doc.Blocks is { Count: > 0 })
        {
            var pairs = new List<(Vector3I, BlockData)>(doc.Blocks.Count);
            foreach (var entry in doc.Blocks)
            {
                // Only load blocks whose type exists in the registry
                if (registry.GetById(entry.TypeId) is not null)
                {
                    pairs.Add((
                        new Vector3I(entry.X, entry.Y, entry.Z),
                        new BlockData(entry.TypeId, entry.Orientation)));
                }
            }

            world.SetBlocks(pairs.Select(p => (p.Item1, p.Item2)).ToList());
        }

        state.MarkClean();
        return true;
    }

    // ── DTOs ────────────────────────────────────────────────────────

    private class ProjectDocument
    {
        public int Version { get; set; }
        public string? Name { get; set; }
        public string? CreatedAt { get; set; }
        public string? ModifiedAt { get; set; }
        public SettingsDto? Settings { get; set; }
        public List<BlockEntry>? Blocks { get; set; }
    }

    private class SettingsDto
    {
        public BoundsDto? WorldBounds { get; set; }
    }

    private class BoundsDto
    {
        public int MinX { get; set; }
        public int MaxX { get; set; }
        public int MinY { get; set; }
        public int MaxY { get; set; }
        public int MinZ { get; set; }
        public int MaxZ { get; set; }
    }

    private class BlockEntry
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Z { get; set; }
        public int TypeId { get; set; }
        public byte Orientation { get; set; }
    }
}
