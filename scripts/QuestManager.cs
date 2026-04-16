using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class QuestManager : Node
{
    [Signal] public delegate void QuestAcceptedEventHandler(string title);
    [Signal] public delegate void QuestProgressedEventHandler(string id, int current, int goal);
    [Signal] public delegate void QuestCompletedEventHandler(string id);

    public List<Quest> ActiveQuests = [];
    public List<string> CompletedQuestIds = [];

    public string CurrentObjective => ActiveQuests.Count > 0 ? ActiveQuests[0].Description : "Explore Atlantis";
    public string CurrentQuestTitle => ActiveQuests.Count > 0 ? ActiveQuests[0].Title : "Objective";

    public void AcceptQuest(string id, string title, string desc, int goal, bool isRepeatable = false)
    {
        if (isRepeatable) CompletedQuestIds.Remove(id);

        if (!ActiveQuests.Any(q => q.ID == id) && !CompletedQuestIds.Contains(id))
        {
            var newQuest = new Quest(id, title, desc, goal);
            var inv = GetNodeOrNull<InventoryManager>("/root/InventoryManager");
            if (inv != null)
            {
                if (id == "main_power_quest")
                {
                    newQuest.CurrentValue = inv.GetItemCount("power_core");
                    GD.Print($"Quest '{title}' started with {newQuest.CurrentValue} cores already in inventory.");
                }
            }

            ActiveQuests.Add(newQuest);
            EmitSignal(SignalName.QuestAccepted, title);
            GD.Print($"Quest Accepted: {title}");
            if (newQuest.IsCompleted) CompleteQuest(newQuest);
        }
    }

    public void ProgressQuest(string id, int amount = 1)
    {
        var quest = ActiveQuests.FirstOrDefault(q => q.ID == id);
        if (quest == null) return;

        quest.CurrentValue += amount;
        EmitSignal(SignalName.QuestProgressed, id, quest.CurrentValue, quest.GoalValue);
        if (quest.IsCompleted) CompleteQuest(quest);
    }

    private void CompleteQuest(Quest quest)
    {
        string id = quest.ID;
        CompletedQuestIds.Add(id);
        ActiveQuests.Remove(quest); // Removes from list so UI can show next quest

        var gm = GetNodeOrNull<GameManager>("/root/GameManager");
        if (gm != null) gm.Gold += 200;

        EmitSignal(SignalName.QuestCompleted, id);
        HandleQuestChains(id);
    }
    public void UpdateQuestProgressFromInventory(string itemId, int currentAmount)
    {
        var quest = ActiveQuests.FirstOrDefault(q => q.ID == itemId || q.ID == "main_power_quest"); 
    
        if (quest != null)
        {
            if (quest.ID == "main_power_quest" && itemId == "power_core")
            {
                quest.CurrentValue = currentAmount;
                EmitSignal(SignalName.QuestProgressed, quest.ID, quest.CurrentValue, quest.GoalValue);
            
                if (quest.IsCompleted) CompleteQuest(quest);
            }
        }
    }

    private void HandleQuestChains(string id)
    {
        switch (id)
        {
            case "explore_atlantis":
                AcceptQuest("main_power_quest", "Power Up", "Find 3 Cores and return to the ControlPanel", 4);
                break;
            case "main_power_quest":
                AcceptQuest("zombie_hunt", "Sector Patrol", "Kill 5 Zombie Sharks", 5);
                break;
            case "zombie_hunt":
                AcceptQuest("zombie_hunt", "Sector Patrol", "Kill 5 Zombie Sharks", 5, true);
                break;
        }
    }

    public void ResetQuests()
    {
        ActiveQuests.Clear();
        CompletedQuestIds.Clear();
    }

    public bool IsQuestCompleted(string id) => CompletedQuestIds.Contains(id);
}