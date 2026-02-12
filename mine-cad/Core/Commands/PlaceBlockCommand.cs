using MineCad.Core.Data;

namespace MineCad.Core.Commands;

/// <summary>
/// Places a single block, storing the previous state for undo.
/// </summary>
public class PlaceBlockCommand : ICommand
{
    private readonly Vector3I _position;
    private readonly BlockData _newBlock;
    private BlockData? _previousBlock;

    public string Description => $"Place block at {_position}";

    public PlaceBlockCommand(Vector3I position, BlockData newBlock)
    {
        _position = position;
        _newBlock = newBlock;
    }

    public void Execute(VoxelWorld world)
    {
        _previousBlock = world.GetBlock(_position);
        world.SetBlock(_position, _newBlock);
    }

    public void Undo(VoxelWorld world)
    {
        if (_previousBlock.HasValue)
            world.SetBlock(_position, _previousBlock.Value);
        else
            world.RemoveBlock(_position);
    }
}
