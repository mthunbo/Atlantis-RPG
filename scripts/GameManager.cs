using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Central Autoload (Singleton) that manages global player stats, currency, 
/// and equipment levels. 
/// </summary>
public partial class GameManager : Node
{
    [ExportGroup("Resources")]
    [Export] public int Gold { get; set; } = 0;
    [Export] public int ArmorScrap { get; set; } = 0;
    [Export] public int HarpoonParts { get; set; } = 0;
    [Export] public int AirCanisters { get; set; } = 0;

    [ExportGroup("Player Stats")]
    [Export] public float MaxAir { get; set; } = 100f;
    [Export] public float DamageResistance { get; set; } = 1.0f; 
    [Export] public int HarpoonDamage { get; set; } = 20;
    [Export] public float Health { get; set; } = 100f;

    [ExportGroup("Upgrade Progression")]
    [Export] public int ArmorLevel { get; set; } = 1;
    [Export] public int AirLevel { get; set; } = 1;
    [Export] public int HarpoonLevel { get; set; } = 1;
    
    [ExportGroup("World State")]
    [Export] public string TargetSpawnName { get; set; } = "DefaultSpawn";

    public string CurrentSaveSlot = "save_1";
    public HashSet<string> CollectedIds = [];

    // Scene Management
    public void ChangeScene(string scenePath) => CallDeferred(MethodName.DefferedChangeScene, scenePath);
    private void DefferedChangeScene(string scenePath) => GetTree().ChangeSceneToFile(scenePath);

    // Loot Methods
    public bool IsItemCollected(string id) => CollectedIds.Contains(id);
    public void AddGold(int amount) { Gold += amount; GD.Print($"Gold: {Gold}"); }
    public void AddArtifact(string type, int amount)
    {
        switch (type.ToLower())
        {
            case "armor": ArmorScrap += amount; break;
            case "harpoon": HarpoonParts += amount; break;
            case "air": AirCanisters += amount; break;
        }
    }
    public void MarkItemAsCollected(string id) 
    {
        if (!CollectedIds.Contains(id)) CollectedIds.Add(id);
    }

    // Gear Upgrade Logic
    public static int GetUpgradeCost(int currentLevel) => currentLevel * 50;

    public bool TryUpgradeAir()
    {
        int cost = GetUpgradeCost(AirLevel);
        if (Gold >= cost)
        {
            Gold -= cost;
            AirLevel++;
            MaxAir += 30.0f;
            return true;
        }
        return false;
    }

    public bool TryUpgradeArmor()
    {
        int cost = GetUpgradeCost(ArmorLevel);
        if (Gold >= cost)
        {
            Gold -= cost;
            ArmorLevel++;
            DamageResistance -= 0.1f;
            GD.Print($"Armor Upgraded! Resistance: {DamageResistance}");
            return true;
        }
        return false;
    }

    public bool TryUpgradeHarpoon()
    {
        int cost = GetUpgradeCost(HarpoonLevel);
        if (Gold >= cost)
        {
            Gold -= cost;
            HarpoonLevel++;
            HarpoonDamage += 5;
            GD.Print($"Harpoon Upgraded! Damage: {HarpoonDamage}");
            return true;
        }
        return false;
    }


    public void ResetStats()
    {
        Gold = 0; ArmorScrap = 0; HarpoonParts = 0; AirCanisters = 0;
        MaxAir = 100f; DamageResistance = 1.0f; HarpoonDamage = 20; Health = 100f;
        ArmorLevel = 1; AirLevel = 1; HarpoonLevel = 1;
        TargetSpawnName = "DefaultSpawn";
        CollectedIds.Clear();
    }
}