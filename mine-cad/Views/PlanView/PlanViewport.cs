using System;
using Godot;
using MineCad.Core.Tools;
using MineCad.Rendering;
using Vector3I = MineCad.Core.Data.Vector3I;
using BlockData = MineCad.Core.Data.BlockData;

namespace MineCad.Views.PlanView;

/// <summary>
/// Main Node2D for the plan view — draws grid, blocks, and routes input to tools.
/// Lives inside a SubViewport.
/// </summary>
public partial class PlanViewport : Node2D
{
    private PlanCamera? _camera;
    private PlanCursor? _cursor;

    // Track last cell during drag to avoid duplicate tool calls
    private (int X, int Z)? _lastDragCell;
    private bool _isToolDragging;
    private ToolButton _dragButton;

    public override void _Ready()
    {
        _camera = GetNode<PlanCamera>("PlanCamera");
        _cursor = GetNode<PlanCursor>("PlanCursor");

        var app = AppController.Instance;
        if (app is null) return;

        app.World.BlockChanged += OnBlockChanged;
        app.World.RegionChanged += OnRegionChanged;
        app.World.WorldCleared += OnWorldCleared;
        app.CurrentLevelChanged += OnLevelChanged;
        app.ContextSettingsChanged += OnContextSettingsChanged;
    }

    public override void _ExitTree()
    {
        var app = AppController.Instance;
        if (app is null) return;

        app.World.BlockChanged -= OnBlockChanged;
        app.World.RegionChanged -= OnRegionChanged;
        app.World.WorldCleared -= OnWorldCleared;
        app.CurrentLevelChanged -= OnLevelChanged;
        app.ContextSettingsChanged -= OnContextSettingsChanged;
    }

    /// <summary>Triggers a full redraw (grid + blocks). Called by PlanCamera on pan/zoom.</summary>
    public void QueueFullRedraw()
    {
        QueueRedraw();
    }

    // ── Event Handlers ──────────────────────────────────────────────

    private void OnBlockChanged(Vector3I pos, BlockData? _) => QueueRedraw();
    private void OnRegionChanged(System.Collections.Generic.IReadOnlyList<Vector3I> _) => QueueRedraw();
    private void OnWorldCleared() => QueueRedraw();
    private void OnLevelChanged(int _) => QueueRedraw();
    private void OnContextSettingsChanged() => QueueRedraw();

    // ── Coordinate Mapping ──────────────────────────────────────────

    /// <summary>Convert world position to grid cell coordinates.</summary>
    public static (int X, int Z) WorldToCell(Vector2 worldPos)
    {
        return (
            Mathf.FloorToInt(worldPos.X / BlueprintTheme.CellSizePx),
            Mathf.FloorToInt(worldPos.Y / BlueprintTheme.CellSizePx));
    }

    /// <summary>Convert grid cell to world position (top-left corner).</summary>
    public static Vector2 CellToWorld(int x, int z)
    {
        return new Vector2(x * BlueprintTheme.CellSizePx, z * BlueprintTheme.CellSizePx);
    }

    /// <summary>Convert screen position to grid cell using the camera transform.</summary>
    public (int X, int Z) ScreenToCell(Vector2 screenPos)
    {
        if (_camera is null) return (0, 0);
        return WorldToCell(_camera.ScreenToWorld(screenPos));
    }

    // ── Visible Range ───────────────────────────────────────────────

    private (int MinX, int MaxX, int MinZ, int MaxZ) GetVisibleGridRange()
    {
        if (_camera is null)
            return (0, 0, 0, 0);

        var viewportSize = GetViewport().GetVisibleRect().Size;
        var topLeft = _camera.ScreenToWorld(Vector2.Zero);
        var bottomRight = _camera.ScreenToWorld(viewportSize);

        int cs = BlueprintTheme.CellSizePx;
        return (
            Mathf.FloorToInt(topLeft.X / cs) - 1,
            Mathf.CeilToInt(bottomRight.X / cs) + 1,
            Mathf.FloorToInt(topLeft.Y / cs) - 1,
            Mathf.CeilToInt(bottomRight.Y / cs) + 1);
    }

    // ── Drawing ─────────────────────────────────────────────────────

    public override void _Draw()
    {
        DrawBackground();
        DrawGrid();
        DrawContextLevels();
        DrawCurrentLevelBlocks();
        DrawOriginMarker();
    }

    private void DrawBackground()
    {
        if (_camera is null) return;
        var viewportSize = GetViewport().GetVisibleRect().Size;
        var topLeft = _camera.ScreenToWorld(Vector2.Zero);
        DrawRect(new Rect2(topLeft, viewportSize / _camera.Zoom), BlueprintTheme.BackgroundColor);
    }

    private void DrawGrid()
    {
        if (_camera is null) return;

        var (minX, maxX, minZ, maxZ) = GetVisibleGridRange();
        int cs = BlueprintTheme.CellSizePx;
        float zoom = _camera.Zoom.X;
        bool drawMinor = zoom >= 0.5f;

        float worldTop = minZ * cs;
        float worldBottom = maxZ * cs;
        float worldLeft = minX * cs;
        float worldRight = maxX * cs;

        // Minor grid lines (every 1 cell)
        if (drawMinor)
        {
            for (int x = minX; x <= maxX; x++)
            {
                if (x % BlueprintTheme.MajorGridInterval == 0) continue;
                float px = x * cs;
                DrawLine(new Vector2(px, worldTop), new Vector2(px, worldBottom),
                    BlueprintTheme.GridLineColor, BlueprintTheme.MinorGridLineWidth);
            }
            for (int z = minZ; z <= maxZ; z++)
            {
                if (z % BlueprintTheme.MajorGridInterval == 0) continue;
                float pz = z * cs;
                DrawLine(new Vector2(worldLeft, pz), new Vector2(worldRight, pz),
                    BlueprintTheme.GridLineColor, BlueprintTheme.MinorGridLineWidth);
            }
        }

        // Major grid lines (every MajorGridInterval cells)
        for (int x = minX; x <= maxX; x++)
        {
            if (x % BlueprintTheme.MajorGridInterval != 0) continue;
            float px = x * cs;
            DrawLine(new Vector2(px, worldTop), new Vector2(px, worldBottom),
                BlueprintTheme.MajorGridLineColor, BlueprintTheme.MajorGridLineWidth);
        }
        for (int z = minZ; z <= maxZ; z++)
        {
            if (z % BlueprintTheme.MajorGridInterval != 0) continue;
            float pz = z * cs;
            DrawLine(new Vector2(worldLeft, pz), new Vector2(worldRight, pz),
                BlueprintTheme.MajorGridLineColor, BlueprintTheme.MajorGridLineWidth);
        }
    }

    private void DrawOriginMarker()
    {
        if (_camera is null) return;

        var (minX, maxX, minZ, maxZ) = GetVisibleGridRange();
        int cs = BlueprintTheme.CellSizePx;
        float worldTop = minZ * cs;
        float worldBottom = maxZ * cs;
        float worldLeft = minX * cs;
        float worldRight = maxX * cs;

        // Vertical line at X=0
        DrawLine(new Vector2(0, worldTop), new Vector2(0, worldBottom),
            BlueprintTheme.OriginMarkerColor, BlueprintTheme.OriginMarkerWidth);
        // Horizontal line at Z=0
        DrawLine(new Vector2(worldLeft, 0), new Vector2(worldRight, 0),
            BlueprintTheme.OriginMarkerColor, BlueprintTheme.OriginMarkerWidth);
    }

    private void DrawCurrentLevelBlocks()
    {
        var app = AppController.Instance;
        if (app is null) return;

        int y = app.CurrentLevel;
        DrawBlocksAtLevel(y, 1.0f, BlueprintTheme.CutPlaneLineWidth);
    }

    private void DrawContextLevels()
    {
        var app = AppController.Instance;
        if (app is null) return;
        if (!app.ContextEnabled) return;

        int y = app.CurrentLevel;
        int count = app.ContextLevelCount;
        float baseOpacity = app.ContextOpacity;

        for (int depth = 1; depth <= count; depth++)
        {
            int contextY = y - depth;
            float alpha = baseOpacity * (1f - depth * 0.2f);
            if (alpha <= 0f) break;
            DrawBlocksAtLevel(contextY, alpha, BlueprintTheme.ContextLineWidth);
        }
    }

    private void DrawBlocksAtLevel(int y, float alpha, float outlineWidth)
    {
        var app = AppController.Instance;
        if (app is null || _camera is null) return;

        int cs = BlueprintTheme.CellSizePx;
        var cellSize = new Vector2(cs, cs);
        float density = HatchPatterns.DensityForZoom(_camera.Zoom.X);
        float hatchLineWidth = outlineWidth >= BlueprintTheme.CutPlaneLineWidth
            ? BlueprintTheme.HatchLineWidthCut
            : BlueprintTheme.HatchLineWidthContext;

        foreach (var (pos, block) in app.World.GetBlocksAtLevel(y))
        {
            var blockType = app.BlockRegistry.GetById(block.TypeId);
            if (blockType is null) continue;

            var washColor = BlueprintTheme.ParseBlockColor(blockType.BlueprintColor)
                with { A = alpha * BlueprintTheme.HatchWashAlpha };
            var lineColor = BlueprintTheme.HatchLineColor with { A = alpha };
            var outlineColor = BlueprintTheme.BlockOutlineColor with { A = alpha };
            var rect = new Rect2(CellToWorld(pos.X, pos.Z), cellSize);

            // Background wash (subtle block-color tint)
            DrawRect(rect, washColor);

            // Hatch pattern in white/light lines
            HatchPatterns.Draw(this, blockType.HatchPattern, rect, lineColor, density, hatchLineWidth);

            // Outline
            DrawRect(rect, outlineColor, false, outlineWidth);
        }
    }

    // ── Input Routing ───────────────────────────────────────────────

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseBtn)
            HandleToolMouseButton(mouseBtn);
        else if (@event is InputEventMouseMotion mouseMotion)
            HandleToolMouseMotion(mouseMotion);
    }

    private void HandleToolMouseButton(InputEventMouseButton e)
    {
        var app = AppController.Instance;
        if (app?.ToolManager.ActiveTool is null) return;

        // Only handle left click for tools (middle/right handled by camera)
        if (e.ButtonIndex != MouseButton.Left) return;

        var (cx, cz) = ScreenToCell(e.Position);
        int y = app.CurrentLevel;
        var cell = new Vector3I(cx, y, cz);

        if (e.Pressed)
        {
            _isToolDragging = true;
            _dragButton = ToolButton.Left;
            _lastDragCell = (cx, cz);
            app.ToolManager.ActiveTool.OnCellPressed(cell, ToolButton.Left);
            GetViewport().SetInputAsHandled();
        }
        else if (_isToolDragging)
        {
            _isToolDragging = false;
            app.ToolManager.ActiveTool.OnCellReleased(cell, ToolButton.Left);
            _lastDragCell = null;
            GetViewport().SetInputAsHandled();
        }
    }

    private void HandleToolMouseMotion(InputEventMouseMotion e)
    {
        var app = AppController.Instance;
        if (app is null) return;

        var (cx, cz) = ScreenToCell(e.Position);

        // Always update cursor
        _cursor?.UpdateCell(cx, cz);

        // Drag routing for active tool
        if (_isToolDragging && app.ToolManager.ActiveTool is not null)
        {
            if (_lastDragCell is null || _lastDragCell.Value.X != cx || _lastDragCell.Value.Z != cz)
            {
                _lastDragCell = (cx, cz);
                int y = app.CurrentLevel;
                var cell = new Vector3I(cx, y, cz);
                app.ToolManager.ActiveTool.OnCellDragged(cell, _dragButton);
            }
        }
    }
}
