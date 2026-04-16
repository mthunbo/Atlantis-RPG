using Godot;
using System;

/// <summary>
/// Specific implementation of BaseEnemy for the Zombie Shark.
/// Handles the specific animation and damage delivery for the bite attack.
/// </summary>
public partial class ZombieShark : BaseEnemy
{
    /// <summary>
    /// Shark-specific implementation of an attack (the bite).
    /// </summary>
    protected override void PerformAttack()
    {
        // Don't interrupt an existing bite animation
        if (_sprite.Animation.ToString().StartsWith("attack") && _sprite.IsPlaying()) return;

        // Visual orientation: Face the player for the bite
        if (_player != null) UpdateDirectionStrings(GlobalPosition.DirectionTo(_player.GlobalPosition));

        _sprite.Play($"attack_{_currentDir}");
        
        // Access global game logic to apply damage
        var gm = GetNodeOrNull<GameManager>("/root/GameManager");
        if (gm != null && _player is Player p) 
        {
            // Uses the 'Damage' variable inherited from BaseEnemy
            p.TakeDamage(Damage * gm.DamageResistance);
        }

        // Start the attack cooldown timer found via NodePath in BaseEnemy
        _attackTimer.Start();
    }
}