using Godot;
using System;
using System.Threading.Tasks;

/// <summary>
/// Core player controller script. Handles 2D movement, animation states, 
/// harpoon combat, and resource synchronization with the GameManager.
/// </summary>
public partial class Player : CharacterBody2D
{
    [ExportGroup("Movement")]
    /// <summary> The maximum movement speed of the diver. </summary>
    [Export] public float Speed = 300.0f;

    [ExportGroup("Prefabs")]
    /// <summary> The Harpoon projectile scene to be instantiated during attacks. </summary>
    [Export] public PackedScene HarpoonScene;
    
    // --- State Variables ---
    /// <summary> Tracks the last known direction (up, down, side) for animation purposes. </summary>
    private string _currentDir = "down"; 
    /// <summary> Logic flag to prevent movement-based animation updates while attacking. </summary>
    private bool _isFiring = false; 
    /// <summary> Prevents further input or damage processing once the player dies. </summary>
    private bool _isDead = false;

    // --- References ---
    /// <summary> Reference to the player's AnimatedSprite2D. </summary>
    private AnimatedSprite2D _animatedSprite;
    /// <summary> Reference to the Timer node controlling the fire rate. </summary>
    private Timer _shootTimer;
    /// <summary> Reference to the Camera2D attached to the Player. </summary>
    private Camera2D _camera;
    
    // --- Stats ---
    /// <summary> Local tracker for the current air supply. </summary>
    private float _currentAir;

    /// <summary>
    /// Initializes player state, connects signals, and handles world-entry positioning.
    /// </summary>
    public override void _Ready()
    {
        base._Ready();
        _animatedSprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        
        // SIGNAL HANDSHAKE: Detects when the "throw" animation finishes to restore movement controls.
        _animatedSprite.AnimationFinished += OnAttackAnimationFinished;

        // AUTOLOAD HANDSHAKE: Fetch global data and handle spawn point logic.
        var gm = GetNode<GameManager>("/root/GameManager");
        Node spawnNode = GetTree().CurrentScene.FindChild(gm.TargetSpawnName, true, false);
        
        if (spawnNode is Marker2D spawnPoint)
        {
            GlobalPosition = spawnPoint.GlobalPosition;
        }

        _currentAir = gm.MaxAir;
        _shootTimer = GetNode<Timer>("ShootTimer");
        _camera = GetNode<Camera2D>("Camera2D");

        // DYNAMIC CAMERA LIMITS: Find the "WorldBounds" node in the current level
        // We look for a ReferenceRect named "WorldBounds" at the root of the current scene.
        if (GetTree().CurrentScene.FindChild("WorldBounds", true, false) is ReferenceRect bounds)
        {
            // Get the global position and size of the rectangle
            Rect2 rect = bounds.GetGlobalRect();

            // Map the rectangle's edges to the Camera's Limit properties
            // This prevents the camera from showing the "black void" outside the designated area.
            _camera.LimitLeft = (int)rect.Position.X;
            _camera.LimitTop = (int)rect.Position.Y;
            _camera.LimitRight = (int)rect.Position.X + (int)rect.Size.X;
            _camera.LimitBottom = (int)rect.Position.Y + (int)rect.Size.Y;

            GD.Print($"Camera limits synchronized to: {rect}");
        }
        else
        {
            GD.Print("No 'WorldBounds' found. Camera will scroll infinitely.");
        }
    }

    /// <summary>
    /// Handles frame-rate independent physics movement and input processing.
    /// </summary>
    /// <param name="delta">Time elapsed since the last physics frame.</param>
    public override void _PhysicsProcess(double delta)
    {
        // Vector-based input mapping (normalized by default)
        Vector2 inputDir = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");

        if (inputDir != Vector2.Zero)
        {
            Velocity = inputDir * Speed;
        }
        else
        {
            // Decelerate toward zero when no input is provided
            Velocity = Velocity.MoveToward(Vector2.Zero, Speed);
        }

        // Apply movement via Godot's physics engine
        MoveAndSlide();

        // Only update movement animations if we aren't currently locked in a firing state
        if (!_isFiring)
        {
            bool isMoving = inputDir != Vector2.Zero;
            UpdateAnimation(inputDir, isMoving);
        }
    }

    /// <summary>
    /// Processes non-physics frame updates, specifically the depletion of oxygen.
    /// </summary>
    /// <param name="delta">Time elapsed since the last process frame.</param>
    public override void _Process(double delta)
    {
        // Continuous air consumption over time
        _currentAir -= (float)delta;
    
        if (_currentAir <= 0)
        {
            // Logic placeholder for oxygen starvation
        }
    }

    /// <summary>
    /// Listens for discrete input events, such as the firing action.
    /// </summary>
    /// <param name="event">The input event captured.</param>
    public override void _Input(InputEvent @event)
    {
        // Trigger attack if the button is pressed and the cooldown timer has finished
        if (@event.IsActionPressed("shoot") && _shootTimer.IsStopped())
        {
            PrepareAttack();
            _shootTimer.Start();
        }
    }

    /// <summary>
    /// Calculates the firing direction based on the mouse position and triggers the attack animation.
    /// </summary>
    private void PrepareAttack()
    {
        _isFiring = true;
        Vector2 mousePos = GetGlobalMousePosition();
        Vector2 distToMouse = mousePos - GlobalPosition;

        // Determine which animation direction to lock into for the attack
        if (Mathf.Abs(distToMouse.X) > Mathf.Abs(distToMouse.Y))
        {
            _currentDir = "side";
            _animatedSprite.FlipH = distToMouse.X < 0; 
        }
        else if (distToMouse.Y < 0)
        {
            _currentDir = "up";
        }
        else
        {
            _currentDir = "down";
        }

        string animToPlay = $"attack_{_currentDir}";
        _animatedSprite.Play(animToPlay);

        // DELAYED EXECUTION: Briefly wait to align the harpoon spawn with the animation "release" frame
        GetTree().CreateTimer(0.1f).Timeout += () => SpawnHarpoon(mousePos);
    }

    /// <summary>
    /// Instantiates and configures the Harpoon projectile in the scene.
    /// </summary>
    /// <param name="mousePos">The world coordinate of the mouse cursor.</param>
    private void SpawnHarpoon(Vector2 mousePos)
    {
        if (!IsInstanceValid(this)) return; 
        if (HarpoonScene == null) return;

        var gm = GetNode<GameManager>("/root/GameManager");
        var h = HarpoonScene.Instantiate<Harpoon>();

        // Set projectile starting properties based on current player state
        h.GlobalPosition = GlobalPosition;
        h.Rotation = (mousePos - GlobalPosition).Angle();
        h.Damage = gm.HarpoonDamage;

        // Add the projectile to the root scene so it moves independently of the player
        GetTree().CurrentScene.AddChild(h);
    }

    /// <summary>
    /// Callback for when an animation finishes. Resets the firing flag to resume movement visuals.
    /// </summary>
    private void OnAttackAnimationFinished()
    {
        if (_animatedSprite.Animation.ToString().StartsWith("attack"))
        {
            _isFiring = false;
        }
    }

    /// <summary>
    /// Updates the player's animation state and orientation based on movement input.
    /// </summary>
    /// <param name="inputDir">The current input vector.</param>
    /// <param name="isMoving">Whether the player is currently providing movement input.</param>
    private void UpdateAnimation(Vector2 inputDir, bool isMoving)
    {
        if (isMoving)
        {
            // Determine primary movement axis for directional animations
            if (Mathf.Abs(inputDir.X) > Mathf.Abs(inputDir.Y))
            {
                _currentDir = "side";
                _animatedSprite.FlipH = inputDir.X < 0;
            }
            else if (inputDir.Y < 0)
            {
                _currentDir = "up";
            }
            else
            {
                _currentDir = "down";
            }
        }

        string state = isMoving ? "walk" : "idle";
        string animationToPlay = $"{state}_{_currentDir}";

        _animatedSprite.Play(animationToPlay);
    }

    /// <summary>
    /// Reduces player health via the GameManager and provides visual feedback.
    /// </summary>
    /// <param name="amount">The amount of damage to take.</param>
    public void TakeDamage(float amount)
    {
        if (_isDead) return;

        var gm = GetNode<GameManager>("/root/GameManager");
        if (gm == null) return;

        gm.Health -= amount;

        _animatedSprite.Modulate = Colors.Red;
        GetTree().CreateTimer(0.15f).Timeout += () => _animatedSprite.Modulate = Colors.White;

        if (gm.Health <= 0)
        {
            _ = Die();
        }
    }

    /// <summary>
    /// Handles player death logic and scene reloading.
    /// </summary>
    private async Task Die()
    {
        if (_isDead) return;
        _isDead = true;
        
        GD.Print("Diver has perished...");

        SetPhysicsProcess(false);
        SetProcess(false);
        GetNode<CollisionShape2D>("CollisionShape2D").SetDeferred("disabled", true);

        string deathAnim = $"death_{_currentDir}";
        _animatedSprite.Play(deathAnim);

        var audio = GetNodeOrNull<AudioManager>("/root/AudioManager");
        audio?.PlayPlayerDeath();

        await ToSignal(_animatedSprite, AnimatedSprite2D.SignalName.AnimationFinished);
        await ToSignal(GetTree().CreateTimer(0.5f), Timer.SignalName.Timeout);

        var gm = GetNode<GameManager>("/root/GameManager");
        gm.Health = 100;
        
        GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
    }
}