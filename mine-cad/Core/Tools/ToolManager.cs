using System;
using System.Collections.Generic;

namespace MineCad.Core.Tools;

/// <summary>
/// Tracks the active tool and provides tool registration/switching.
/// </summary>
public class ToolManager
{
    private readonly Dictionary<string, ITool> _tools = new(StringComparer.OrdinalIgnoreCase);

    public ITool? ActiveTool { get; private set; }

    /// <summary>Fired when the active tool changes.</summary>
    public event Action<ITool?>? ActiveToolChanged;

    public void Register(ITool tool)
    {
        _tools[tool.Name] = tool;
    }

    public void SetActiveTool(string name)
    {
        ActiveTool?.OnCancel();

        if (_tools.TryGetValue(name, out var tool))
        {
            ActiveTool = tool;
            ActiveToolChanged?.Invoke(tool);
        }
    }

    public ITool? GetTool(string name)
        => _tools.TryGetValue(name, out var tool) ? tool : null;

    public IEnumerable<ITool> GetAllTools() => _tools.Values;
}
