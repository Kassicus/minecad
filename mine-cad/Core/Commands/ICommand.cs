using MineCad.Core.Data;

namespace MineCad.Core.Commands;

/// <summary>
/// A reversible edit operation on the voxel world.
/// </summary>
public interface ICommand
{
    string Description { get; }
    void Execute(VoxelWorld world);
    void Undo(VoxelWorld world);
}
