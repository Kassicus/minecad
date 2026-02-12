using System.Collections.Generic;
using MineCad.Core.Data;

namespace MineCad.Core.Commands;

/// <summary>
/// Groups multiple commands as a single undo/redo step.
/// </summary>
public class BatchCommand : ICommand
{
    private readonly IReadOnlyList<ICommand> _commands;

    public string Description { get; }

    public BatchCommand(IReadOnlyList<ICommand> commands, string? description = null)
    {
        _commands = commands;
        Description = description ?? $"Batch ({commands.Count} operations)";
    }

    public void Execute(VoxelWorld world)
    {
        foreach (var cmd in _commands)
            cmd.Execute(world);
    }

    public void Undo(VoxelWorld world)
    {
        // Undo in reverse order
        for (int i = _commands.Count - 1; i >= 0; i--)
            _commands[i].Undo(world);
    }
}
