using Godot;
using System;

/// <summary>
/// A data container representing a single mission or objective.
/// This class stores quest metadata and tracks progress toward a specific goal.
/// </summary>
public partial class Quest
{
    [ExportGroup("Quest Metadata")]
    /// <summary> Unique identifier for the quest (e.g., "clear_sharks"). Used for lookups in the GameManager. </summary>
    [Export] public string ID { get; set; }

    /// <summary> The display name of the quest shown to the player in the UI. </summary>
    [Export] public string Title { get; set; }

    /// <summary> A detailed explanation of what the player needs to do. </summary>
    [Export] public string Description { get; set; }

    [ExportGroup("Progress Tracking")]
    /// <summary> The target amount required to finish the quest (e.g., kill 5 sharks). </summary>
    [Export] public int GoalValue { get; set; }

    /// <summary> The current progress the player has made toward the GoalValue. </summary>
    [Export] public int CurrentValue { get; set; }

    /// <summary> 
    /// Logic Flag: Returns true if the CurrentValue has met or exceeded the GoalValue.
    /// This is a calculated property that updates automatically when progress changes.
    /// </summary>
    public bool IsCompleted => CurrentValue >= GoalValue;

    /// <summary>
    /// Constructor to initialize a new Quest object with specific parameters.
    /// </summary>
    /// <param name="id">Internal ID for logic checks.</param>
    /// <param name="title">The name of the quest for the UI.</param>
    /// <param name="description">The flavor text/instructions.</param>
    /// <param name="goal">The number required for completion.</param>
    public Quest(string id, string title, string description, int goal)
    {
        // ASSIGNMENT: Initializing the data structure
        ID = id;
        Title = title;
        Description = description;
        GoalValue = goal;
        
        // Always start quests at zero progress
        CurrentValue = 0;
    }
}