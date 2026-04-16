using Godot;
using System;

/// <summary>
/// A projectile script that moves in a straight line and handles damage application
/// upon colliding with enemies or the environment.
/// </summary>
public partial class Harpoon : Area2D
{
    [ExportGroup("Projectile Stats")]
    /// <summary> How fast the harpoon travels through the water. </summary>
    [Export] public float Speed = 200.0f;

    /// <summary> The amount of health to subtract from an enemy on impact. 
    /// Note: This is usually overridden by the Player's current stats upon spawning. 
    /// </summary>
    [Export] public int Damage = 20;

    /// <summary>
    /// Connects collision signals when the projectile enters the scene.
    /// </summary>
    public override void _Ready()
    {
        // SIGNAL HANDSHAKE: Listen for when the harpoon's collision shape overlaps another body.
        BodyEntered += OnBodyEntered;
    }

    /// <summary>
    /// Updates the projectile's position every physics frame.
    /// </summary>
    /// <param name="delta">Time elapsed since the last physics frame.</param>
    public override void _PhysicsProcess(double delta)
    {
        // MOVEMENT LOGIC: Moves the harpoon forward along its own X-axis (Right).
        // Since the Player script sets the harpoon's Rotation on spawn, Transform.X 
        // represents the "forward" direction relative to that rotation.
        Position += Transform.X * Speed * (float)delta;
    }

    /// <summary>
    /// Handles logic for different types of collisions.
    /// </summary>
    /// <param name="body">The Node2D the harpoon collided with.</param>
    private void OnBodyEntered(Node2D body)
    {
        // COLLISION FILTERING: Check if the hit object is a ZombieShark
        if (body is ZombieShark shark) 
        {
            shark.TakeDamage(Damage);
            GD.Print("Direct hit on Shark!");
            
            // CLEANUP: Destroy the harpoon so it doesn't pass through the enemy
            QueueFree();
            return;
        }

        // ENVIRONMENT CHECK: Check if the hit object is part of the level geometry
        if (body is TileMapLayer || body is StaticBody2D)
        {
            GD.Print("Harpoon hit a wall.");
            QueueFree();
            return;
        }
    
        // DEFAULT CLEANUP: If it hits anything else unexpected, destroy it.
        QueueFree();
    }

    /// <summary>
    /// Cleans up the node if it leaves the viewable screen area.
    /// This should be connected to a VisibleOnScreenNotifier2D's 'screen_exited' signal in the editor.
    /// </summary>
    private void OnScreenExited() => QueueFree();
}