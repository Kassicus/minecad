using MineCad.Core.Data;

namespace MineCad.Core.Commands;

/// <summary>
/// Removes a single block, storing the previous state for undo.
/// </summary>
public class RemoveBlockCommand : ICommand
{
    private readonly Vector3I _position;
    private BlockData? _previousBlock;

    public string Description => $"Remove block at {_position}";

    public RemoveBlockCommand(Vector3I position)
    {
        _position = position;
    }

    public void Execute(VoxelWorld world)
    {
        _previousBlock = world.GetBlock(_position);
        world.RemoveBlock(_position);
    }

    public void Undo(VoxelWorld world)
    {
        if (_previousBlock.HasValue)
            world.SetBlock(_position, _previousBlock.Value);
    }
}
