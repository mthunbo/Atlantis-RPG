using Godot;
using System;

/// <summary>
/// A generic collectible item that provides upgrade materials to the player.
/// This class handles different types of artifacts using an Enum and updates
/// its visual representation accordingly.
/// </summary>
public partial class Artifact : Area2D
{
    /// <summary> Defines the specific category of upgrade material this artifact provides. </summary>
    public enum ArtifactType { Armor, Harpoon, Air }
    
    [ExportGroup("Artifact Configuration")]
    /// <summary> Determines which pool of resources this item contributes to in the GameManager. </summary>
    [Export] public ArtifactType MyType = ArtifactType.Armor;

    /// <summary> The amount of resource units this specific pickup is worth. </summary>
    [Export] public int Value = 1;

    /// <summary>
    /// Initializes the artifact by connecting signals and setting up visuals.
    /// </summary>
    public override void _Ready()
    {
        // SIGNAL HANDSHAKE: Connect the collection trigger.
        BodyEntered += OnBodyEntered;
        
        // Initializing visuals based on the selected Exported Type.
        UpdateVisuals();
    }

    /// <summary>
    /// Triggered when a body overlaps with the Artifact. 
    /// Sends data to the GameManager and cleans up the node.
    /// </summary>
    /// <param name="body">The Node2D that triggered the collection.</param>
    private void OnBodyEntered(Node2D body)
    {
        // Check if the entity is the Player.
        if (body is Player)
        {
            // ACCESSING AUTOLOAD: Reference the global GameManager.
            var gm = GetNode<GameManager>("/root/GameManager");
            
            // LOGIC HANDSHAKE: We convert the Enum to a string (e.g., "Armor") to match 
            // the GameManager's string-based 'AddArtifact' logic.
            gm.AddArtifact(MyType.ToString(), Value);
            
            // CLEANUP: Remove the item from the world so it cannot be collected again.
            QueueFree();
        }
    }

    /// <summary>
    /// Adjusts the Sprite2D's modulate color based on the ArtifactType.
    /// This provides immediate visual feedback in both the editor and gameplay.
    /// </summary>
    private void UpdateVisuals()
    {
        // REFERENCE: Fetches the required child sprite.
        var sprite = GetNode<Sprite2D>("Sprite2D");
        
        // VISUAL LOGIC: Map specific colors to specific artifact types for easy identification.
        switch (MyType)
        {
            case ArtifactType.Armor: 
                sprite.Modulate = Colors.Orange; 
                break;
            case ArtifactType.Harpoon: 
                sprite.Modulate = Colors.Yellow; 
                break;
            case ArtifactType.Air: 
                sprite.Modulate = Colors.Cyan; 
                break;
        }
    }
}