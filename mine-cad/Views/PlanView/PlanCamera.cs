using Godot;
using MineCad.Rendering;

namespace MineCad.Views.PlanView;

/// <summary>
/// Camera2D for the plan view — middle-mouse/right-mouse pan, scroll zoom, WASD keyboard pan.
/// </summary>
public partial class PlanCamera : Camera2D
{
    private bool _isDragging;
    private Vector2 _dragStartMouse;
    private Vector2 _dragStartOffset;

    private const float KeyboardPanSpeed = 300f;
    private const float ZoomStep = 0.1f;

    public override void _Ready()
    {
        // Start centered at origin
        Offset = Vector2.Zero;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseBtn)
            HandleMouseButton(mouseBtn);
        else if (@event is InputEventMouseMotion mouseMotion)
            HandleMouseMotion(mouseMotion);
    }

    public override void _Process(double delta)
    {
        HandleKeyboardPan((float)delta);
    }

    private void HandleMouseButton(InputEventMouseButton e)
    {
        // Middle or right mouse for panning
        if (e.ButtonIndex is MouseButton.Middle or MouseButton.Right)
        {
            if (e.Pressed)
            {
                _isDragging = true;
                _dragStartMouse = e.GlobalPosition;
                _dragStartOffset = Offset;
            }
            else
            {
                _isDragging = false;
            }
            GetViewport().SetInputAsHandled();
            return;
        }

        // Scroll for zoom
        if (e.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            float direction = e.ButtonIndex == MouseButton.WheelUp ? 1f : -1f;
            ApplyZoom(direction, e.Position);
            GetViewport().SetInputAsHandled();
        }
    }

    private void HandleMouseMotion(InputEventMouseMotion e)
    {
        if (!_isDragging)
            return;

        var delta = e.GlobalPosition - _dragStartMouse;
        Offset = _dragStartOffset - delta / Zoom;
        NotifyRedraw();
        GetViewport().SetInputAsHandled();
    }

    private void ApplyZoom(float direction, Vector2 mousePos)
    {
        float oldZoomVal = Zoom.X;

        // Compute new zoom
        float newZoomVal = oldZoomVal + direction * ZoomStep * oldZoomVal;
        newZoomVal = Mathf.Clamp(newZoomVal, BlueprintTheme.MinZoom, BlueprintTheme.MaxZoom);

        if (Mathf.IsEqualApprox(newZoomVal, oldZoomVal))
            return;

        // Zoom toward cursor: adjust offset so the world point under the cursor stays fixed
        var viewportSize = GetViewport().GetVisibleRect().Size;
        var mouseOffset = mousePos - viewportSize / 2f;

        Offset += mouseOffset / oldZoomVal - mouseOffset / newZoomVal;
        Zoom = new Vector2(newZoomVal, newZoomVal);
        NotifyRedraw();
    }

    private void HandleKeyboardPan(float delta)
    {
        var dir = Vector2.Zero;
        if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up))
            dir.Y -= 1;
        if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down))
            dir.Y += 1;
        if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left))
            dir.X -= 1;
        if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right))
            dir.X += 1;

        if (dir == Vector2.Zero)
            return;

        // Scale speed inversely with zoom so panning feels consistent
        Offset += dir.Normalized() * KeyboardPanSpeed * delta / Zoom.X;
        NotifyRedraw();
    }

    /// <summary>Convert a screen-space position to world coordinates.</summary>
    public Vector2 ScreenToWorld(Vector2 screenPos)
    {
        var viewportSize = GetViewport().GetVisibleRect().Size;
        return Offset + (screenPos - viewportSize / 2f) / Zoom;
    }

    private void NotifyRedraw()
    {
        if (GetParent() is PlanViewport viewport)
            viewport.QueueFullRedraw();
    }
}
