using Godot;
using System;

/// <summary>
/// The abstract parent class for all enemy AI. 
/// Handles the core Finite State Machine (FSM), generic movement physics, 
/// health management, and player detection signals.
/// </summary>
public abstract partial class BaseEnemy : CharacterBody2D
{
    /// <summary> Defines the shared behavioral states available to all enemy types. </summary>
    public enum EnemyState { Idle, Patrol, Chase, Attack, Dead }

    [ExportGroup("Node Setup")]
    /// <summary> Assign the Area2D used for player detection (e.g., "DetectionArea"). </summary>
    [Export] public NodePath DetectionAreaPath;
    /// <summary> Assign the Area2D used for attack range (e.g., "BiteArea"). </summary>
    [Export] public NodePath AttackAreaPath;
    /// <summary> Assign the Timer used for attack cooldowns (e.g., "BiteTimer"). </summary>
    [Export] public NodePath AttackTimerPath;


    [ExportGroup("Movement Stats")]
    /// <summary> Speed of the enemy while in the Patrol state. </summary>
    [Export] public float PatrolSpeed = 50f;
    /// <summary> Speed of the enemy while actively pursuing the player. </summary>
    [Export] public float ChaseSpeed = 80f;
    /// <summary> The maximum distance from the start position the enemy will choose a patrol point. </summary>
    [Export] public float PatrolRadius = 100f;


    [ExportGroup("Combat Stats")]
    /// <summary> The starting health pool for this enemy type. </summary>
    [Export] public int MaxHealth = 100;
    /// <summary> Generic damage value used by the PerformAttack method. </summary>
    [Export] public float Damage = 20f;


    [ExportGroup("AI Timing")]
    /// <summary> How long the enemy waits at a patrol target before choosing a new one. </summary>
    [Export] public float WaitTime = 3.0f;
    /// <summary> Maximum time an enemy will chase before giving up. </summary>
    [Export] public float MaxChaseTime = 5.0f;
    /// <summary> The duration the enemy must rest after a chase before it can chase again. </summary>
    [Export] public float ChaseCooldown = 3.0f;


    [ExportGroup("Questing")]
    /// <summary> 
    /// The ID used by the GameManager to track kills (e.g., "clear_sharks"). 
    /// </summary>
    [Export] public string EnemyId = "generic_enemy";

    // Protected variables
    
    /// <summary> Current active state in the FSM. </summary>
    protected EnemyState _currentState = EnemyState.Idle;
    /// <summary> Countdown timer for Idle or other timed states. </summary>
    protected float _stateTimer = 0f;
    /// <summary> Tracks how long the current chase has lasted. </summary>
    protected float _chaseDuration = 0f;
    /// <summary> Countdown for the post-chase cooldown. </summary>
    protected float _cooldownTimer = 0f;
    /// <summary> Safety timer to reset the enemy if it gets stuck on geometry. </summary>
    protected float _stuckTimer = 0f;
    /// <summary> Direction suffix for animations. </summary>
    protected string _currentDir = "down";
    /// <summary> Flag set by AttackArea signals. </summary>
    protected bool _isPlayerInAttackRange = false;
    /// <summary> Prevents logic execution after death. </summary>
    protected bool _isDead = false; 
    /// <summary> Internal health tracker initialized from MaxHealth. </summary>
    protected int _currentHealth;

    // References
    
    /// <summary> Reference to the player, populated via DetectionArea. </summary>
    protected Node2D _player = null;
    /// <summary> Reference to the child AnimatedSprite2D. </summary>
    protected AnimatedSprite2D _sprite;
    /// <summary> Timer controlling the rate of attacks. </summary>
    protected Timer _attackTimer;
    /// <summary> The current coordinate the enemy is navigating toward. </summary>
    protected Vector2 _patrolTarget;
    /// <summary> The spawn position used as the center of the patrol area. </summary>
    protected Vector2 _startPos;

    /// <summary>
    /// Initializes shared references using Exported NodePaths and connects common AI signals.
    /// </summary>
    public override void _Ready()
    {
        _currentHealth = MaxHealth;
        _sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        _startPos = GlobalPosition;
        
        _attackTimer = GetNode<Timer>(AttackTimerPath);
        
        _sprite.AnimationFinished += OnAnimationFinished;

        var detect = GetNode<Area2D>(DetectionAreaPath);
        detect.BodyEntered += (body) => { if (body is Player p) _player = p; };
        detect.BodyExited += (body) => { if (body is Player p) _player = null; };

        var attackArea = GetNode<Area2D>(AttackAreaPath);
        attackArea.BodyEntered += (body) => { if (body is Player) _isPlayerInAttackRange = true; };
        attackArea.BodyExited += (body) => { if (body is Player) _isPlayerInAttackRange = false; };

        SetState(EnemyState.Idle, WaitTime);
    }

    /// <summary>
    /// Core physics loop. Handles timer ticking and orchestrates FSM transitions and logic.
    /// </summary>
    public override void _PhysicsProcess(double delta)
    {
        if (_isDead) return;
        float fDelta = (float)delta;

        if (_cooldownTimer > 0) _cooldownTimer -= fDelta;

        HandleStateTransitions();
        ExecuteStateLogic(fDelta);

        MoveAndSlide();
        
        if (_currentState != EnemyState.Attack && GetRealVelocity().Length() > 5f)
            UpdateDirectionStrings(GetRealVelocity());
        
        UpdateAnimations();
    }

    /// <summary>
    /// Evaluates proximity and detection flags to switch FSM states based on priority.
    /// </summary>
    private void HandleStateTransitions()
    {
        if (_isPlayerInAttackRange)
        {
            if (_currentState != EnemyState.Attack) SetState(EnemyState.Attack);
        }
        else if (_player != null && _cooldownTimer <= 0)
        {
            if (_currentState != EnemyState.Chase && _currentState != EnemyState.Attack) 
                SetState(EnemyState.Chase);
        }
        else if (_player == null && _currentState == EnemyState.Chase)
        {
            SetState(EnemyState.Idle, 1.0f);
        }
    }

    /// <summary>
    /// Handles movement and specific behavior logic for the current active state.
    /// </summary>
    protected virtual void ExecuteStateLogic(float delta)
    {
        switch (_currentState)
        {
            case EnemyState.Attack:
                Velocity = Vector2.Zero;
                if (_attackTimer.IsStopped()) PerformAttack();
                break;

            case EnemyState.Chase:
                if (IsInstanceValid(_player))
                {
                    Velocity = GlobalPosition.DirectionTo(_player.GlobalPosition) * ChaseSpeed;
                    _chaseDuration += delta;
                    if (_chaseDuration >= MaxChaseTime) StartChaseCooldown();
                }
                break;

            case EnemyState.Patrol:
                Velocity = GlobalPosition.DirectionTo(_patrolTarget) * PatrolSpeed;
                _stuckTimer += delta;
                if (GlobalPosition.DistanceTo(_patrolTarget) < 15f || _stuckTimer > 8.0f)
                    SetState(EnemyState.Idle, WaitTime);
                break;

            case EnemyState.Idle:
                Velocity = Velocity.MoveToward(Vector2.Zero, PatrolSpeed * delta);
                _stateTimer -= delta;
                if (_stateTimer <= 0) SetState(EnemyState.Patrol);
                break;
        }
    }

    /// <summary>
    /// Switches the AI state and resets relevant internal timers and targets.
    /// </summary>
    protected void SetState(EnemyState newState, float duration = 0f)
    {
        _currentState = newState;
        _stateTimer = duration;
        _stuckTimer = 0f; 
        if (newState != EnemyState.Chase) _chaseDuration = 0f;
        if (newState == EnemyState.Patrol) _patrolTarget = GetNewPatrolPoint();
        if (newState == EnemyState.Idle) Velocity = Vector2.Zero;
    }

    /// <summary> 
    /// Abstract method forced upon all child classes. 
    /// This is where the specific "Bite", "Zap", or "Ram" code lives.
    /// </summary>
    protected abstract void PerformAttack();

    /// <summary>
    /// Callback for animation completion. Decides whether to continue attacking or resume movement.
    /// </summary>
    protected virtual void OnAnimationFinished()
    {
        if (_sprite.Animation.ToString().StartsWith("attack") && !_isDead)
        {
            // After an attack ends, check if we should go back to chasing or idling.
            if (!_isPlayerInAttackRange)
            {
                if (_player != null && _cooldownTimer <= 0) SetState(EnemyState.Chase);
                else SetState(EnemyState.Idle, 1.0f);
            }
        }
    }

    /// <summary>
    /// Triggers the chase cooldown period and clears the current player target.
    /// </summary>
    protected void StartChaseCooldown()
    {
        _cooldownTimer = ChaseCooldown;
        _player = null; 
        SetState(EnemyState.Idle, WaitTime);
    }

    /// <summary>
    /// Updates the AnimatedSprite2D to play walk/idle cycles based on state.
    /// </summary>
    protected virtual void UpdateAnimations()
    {
        if (_currentState == EnemyState.Attack || _currentState == EnemyState.Dead) return;
        bool isMoving = GetRealVelocity().Length() > 5.0f;
        string activity = isMoving ? "walk" : "idle";
        _sprite.Play($"{activity}_{_currentDir}");
    }

    /// <summary>
    /// Logic to determine direction strings (up, down, side) for 2D cardinal movement.
    /// </summary>
    protected virtual void UpdateDirectionStrings(Vector2 moveVec)
    {
        if (Mathf.Abs(moveVec.X) > Mathf.Abs(moveVec.Y))
        {
            _currentDir = "side";
            _sprite.FlipH = moveVec.X < 0;
        }
        else
        {
            _currentDir = moveVec.Y < 0 ? "up" : "down";
        }
    }

    /// <summary>
    /// Calculates a random target point within the defined patrol radius.
    /// </summary>
    protected virtual Vector2 GetNewPatrolPoint()
    {
        RandomNumberGenerator rng = new();
        rng.Randomize();
        float angle = rng.RandfRange(0, Mathf.Tau);
        float distance = rng.RandfRange(PatrolRadius * 0.5f, PatrolRadius);
        return _startPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
    }

    /// <summary>
    /// Generic damage handler. Updates health and provides red modulate visual feedback.
    /// </summary>
    public void TakeDamage(int amount)
    {
        if (_isDead) return;
        _currentHealth -= amount;
        
        _sprite.Modulate = Colors.Red;
        GetTree().CreateTimer(0.1f).Timeout += () => { if (IsInstanceValid(this)) _sprite.Modulate = Colors.White; };
        
        if (_currentHealth <= 0) Die();
    }

    /// <summary>
    /// Handles death logic: sets state, stops physics, and notifies the Quest system via EnemyId.
    /// </summary>
    protected virtual void Die()
    {
        _isDead = true;
        Velocity = Vector2.Zero;
    
        var qm = GetNodeOrNull<QuestManager>("/root/QuestManager");
        qm?.ProgressQuest(EnemyId, 1);
    
        _sprite.Play($"idle_{_currentDir}"); 
        _sprite.Modulate = new Color(1, 0, 0, 0.5f);
        GetTree().CreateTimer(0.5f).Timeout += () => QueueFree();
    }
}