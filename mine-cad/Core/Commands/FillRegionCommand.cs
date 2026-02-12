using System.Collections.Generic;
using MineCad.Core.Data;

namespace MineCad.Core.Commands;

/// <summary>
/// Fills a set of positions with a block type, storing previous state for undo.
/// </summary>
public class FillRegionCommand : ICommand
{
    private readonly IReadOnlyList<Vector3I> _positions;
    private readonly BlockData _fillBlock;
    private Dictionary<Vector3I, BlockData?>? _previousState;

    public string Description { get; }

    public FillRegionCommand(IReadOnlyList<Vector3I> positions, BlockData fillBlock, string? description = null)
    {
        _positions = positions;
        _fillBlock = fillBlock;
        Description = description ?? $"Fill {positions.Count} blocks";
    }

    public void Execute(VoxelWorld world)
    {
        _previousState = new Dictionary<Vector3I, BlockData?>();
        var toSet = new List<(Vector3I Pos, BlockData Block)>();

        foreach (var pos in _positions)
        {
            _previousState[pos] = world.GetBlock(pos);
            toSet.Add((pos, _fillBlock));
        }

        world.SetBlocks(toSet);
    }

    public void Undo(VoxelWorld world)
    {
        if (_previousState is null)
            return;

        var toSet = new List<(Vector3I Pos, BlockData Block)>();
        var toRemove = new List<Vector3I>();

        foreach (var (pos, prev) in _previousState)
        {
            if (prev.HasValue)
                toSet.Add((pos, prev.Value));
            else
                toRemove.Add(pos);
        }

        if (toSet.Count > 0)
            world.SetBlocks(toSet);
        if (toRemove.Count > 0)
            world.RemoveBlocks(toRemove);
    }
}
