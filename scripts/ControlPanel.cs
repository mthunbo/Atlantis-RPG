using Godot;
using System.Linq;

public partial class ControlPanel : Area2D
{
    private bool _playerInRange = false;

    public override void _Ready()
    {
        BodyEntered += (body) => { if (body is Player) _playerInRange = true; };
        BodyExited += (body) => { if (body is Player) _playerInRange = false; };
    }

    public override void _Input(InputEvent @event)
    {
        if (_playerInRange && Input.IsActionJustPressed("ui_accept"))
        {
            var ui = GetNode<UIManager>("/root/UIManager");
            var qm = GetNode<QuestManager>("/root/QuestManager");

            if (qm.ActiveQuests.Any(q => q.ID == "explore_atlantis"))
            {
                qm.ProgressQuest("explore_atlantis", 1); 
            }

            var quest = qm.ActiveQuests.FirstOrDefault(q => q.ID == "main_power_quest");

            if (quest != null && quest.CurrentValue == 0)
            {
                ui.OpenPowerPlantStatus("SYSTEM ERROR:\nGrid Offline. 3 Power Cores required.");
            }
            else if (quest != null && quest.CurrentValue > 0 && quest.CurrentValue < 3)
            {
                ui.OpenPowerPlantStatus($"INCOMPLETE:\nOnly {quest.CurrentValue}/3 cores found.");
            }
            else if (quest != null && quest.CurrentValue == 3)
            {
                qm.ProgressQuest("main_power_quest", 1);
                ui.OpenPowerPlantStatus("SUCCESS:\nCores installed. Grid Online.");
            }
        }
    }
}