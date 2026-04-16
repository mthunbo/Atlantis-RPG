using Godot;
using System;

public partial class Workbench : Area2D
{
    private bool _canInteract = false;

    public override void _Ready()
    {
        BodyEntered += (body) => { if (body is Player) _canInteract = true; };
        BodyExited += (body) => { if (body is Player) _canInteract = false; };
    }

    public override void _Input(InputEvent @event)
    {
        if (!_canInteract) return;

        if (Input.IsActionJustPressed("ui_accept"))
        {
            var ui = GetNode<UIManager>("/root/UIManager");
            
            if (!ui.WorkbenchUI.Visible)
            {
                ui.OpenWorkbench();
            }
            else
            {
                ui.OnCloseWorkbenchPressed();
            }
        }
    }
}