using Godot;
using System;

/// <summary>
/// A versatile scene transition trigger. Can be configured to trigger 
/// automatically on contact or manually via a button press.
/// </summary>
public partial class SceneTrigger : Area2D
{
    [ExportGroup("Transition Settings")]
    [Export] public string TargetScenePath;
    [Export] public string TargetSpawnName = "DefaultSpawn";

    [ExportGroup("Interaction Logic")]
    [Export] public bool IsManual = true;

    private bool _playerInZone = false;

    public override void _Ready()
    {
        BodyEntered += (body) => 
        { 
            if (body is Player) 
            {
                _playerInZone = true;
                if (!IsManual) TriggerTransition();
            }
        };

        BodyExited += (body) => { if (body is Player) _playerInZone = false; };
    }

    public override void _Input(InputEvent @event)
    {
        if (IsManual && _playerInZone && Input.IsActionJustPressed("ui_accept"))
        {
            TriggerTransition();
        }
    }

    /// <summary>
    /// Communicates with the GameManager to pass spawn data and initiate the scene swap.
    /// </summary>
    private void TriggerTransition()
    {
        var gm = GetNode<GameManager>("/root/GameManager");
        gm.TargetSpawnName = TargetSpawnName;
        gm.ChangeScene(TargetScenePath);
    }
}