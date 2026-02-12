using System;
using Godot;

namespace MineCad.UI.Dialogs;

/// <summary>
/// "Save changes to {name}?" dialog with Save / Don't Save / Cancel.
/// </summary>
public partial class SaveConfirmDialog : ConfirmationDialog
{
    public enum Result { Save, DontSave, Cancel }

    private Action<Result>? _callback;

    public void Show(string projectName, Action<Result> callback)
    {
        _callback = callback;
        DialogText = $"Save changes to \"{projectName}\"?";
        Title = "Unsaved Changes";

        OkButtonText = "Save";
        CancelButtonText = "Cancel";

        // Add "Don't Save" as a custom button
        var dontSaveBtn = AddButton("Don't Save", true, "dont_save");

        PopupCentered(new Vector2I(380, 140));
    }

    public override void _Ready()
    {
        Confirmed += () => _callback?.Invoke(Result.Save);
        Canceled += () => _callback?.Invoke(Result.Cancel);
        CustomAction += OnCustomAction;
    }

    private void OnCustomAction(StringName action)
    {
        if (action == "dont_save")
        {
            _callback?.Invoke(Result.DontSave);
            Hide();
        }
    }
}
