using Godot;

/// <summary>
/// A collectible quest item. Progresses the assigned quest by 1.
/// </summary>
public partial class PowerCore : Area2D
{
    [Export] public string ItemId = "power_core"; 
    [Export] public string UniqueId;

    public override void _Ready()
    {
        if (string.IsNullOrEmpty(UniqueId)) 
        {
            UniqueId = GetPath().ToString();
        }

        var gm = GetNodeOrNull<GameManager>("/root/GameManager");
        if (gm != null && gm.IsItemCollected(UniqueId))
        {
            QueueFree();
            return;
        }

        BodyEntered += (body) => {
            if (body is Player) 
            {
                var inv = GetNodeOrNull<InventoryManager>("/root/InventoryManager");
                inv?.AddItem(ItemId, 1);
                gm?.MarkItemAsCollected(UniqueId);
                var audio = GetNode<AudioManager>("/root/AudioManager");
                audio.PlayPowerCorePickup();
                QueueFree();
            }
        };
    }
}