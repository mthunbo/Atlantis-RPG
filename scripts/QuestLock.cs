using Godot;

/// <summary>
/// A physical barrier that deletes itself once a specific quest is marked completed.
/// Works across level boundaries via the QuestManager Autoload.
/// </summary>
public partial class QuestLock : StaticBody2D
{
    [Export] public string RequiredQuestId = "main_power_quest";
    
    public override void _Process(double delta)
    {
        var qm = GetNodeOrNull<QuestManager>("/root/QuestManager");
        
        if (qm != null && qm.IsQuestCompleted(RequiredQuestId))
        {
            GD.Print($"Quest {RequiredQuestId} detected as complete. Opening Lock.");
            QueueFree(); // Door vanishes
        }
    }
}