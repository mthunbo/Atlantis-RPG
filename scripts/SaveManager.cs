using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Linq;

public static class SaveManager
{
    private const string SaveFolder = "user://saves/";

    public static void SaveGame(string slotName, GameManager gm, QuestManager qm, InventoryManager inv)
    {
        if (!DirAccess.DirExistsAbsolute(SaveFolder))
            DirAccess.MakeDirRecursiveAbsolute(SaveFolder);

        var saveData = new SaveData
        {
            Gold = gm.Gold,
            ArmorScrap = gm.ArmorScrap,
            HarpoonParts = gm.HarpoonParts,
            MaxAir = gm.MaxAir,
            DamageResistance = gm.DamageResistance,
            HarpoonDamage = gm.HarpoonDamage,
            ArmorLevel = gm.ArmorLevel,
            HarpoonLevel = gm.HarpoonLevel,
            CompletedQuestIds = qm.CompletedQuestIds,
            Inventory = inv.GetRawInventory(),
            CollectedItemIds = [.. gm.CollectedIds]

        };

        string jsonString = JsonSerializer.Serialize(saveData);
        string fullPath = $"{SaveFolder}{slotName}.json";
        
        using var file = FileAccess.Open(fullPath, FileAccess.ModeFlags.Write);
        file.StoreString(jsonString);
        
        GD.Print($"Game saved to {fullPath}");
    }

    public static void LoadGame(string slotName, GameManager gm, QuestManager qm, InventoryManager inv)
    {
        string fullPath = $"{SaveFolder}{slotName}.json";
        if (!FileAccess.FileExists(fullPath)) return;

        using var file = FileAccess.Open(fullPath, FileAccess.ModeFlags.Read);
        SaveData data = JsonSerializer.Deserialize<SaveData>(file.GetAsText());

        if (data != null)
        {
            gm.Gold = data.Gold;
            gm.ArmorScrap = data.ArmorScrap;
            gm.HarpoonParts = data.HarpoonParts;
            gm.MaxAir = data.MaxAir;
            gm.DamageResistance = data.DamageResistance;
            gm.HarpoonDamage = data.HarpoonDamage;
            gm.ArmorLevel = data.ArmorLevel;
            gm.HarpoonLevel = data.HarpoonLevel;
            
            qm.CompletedQuestIds = data.CompletedQuestIds ?? new List<string>();
            inv.LoadInventory(data.Inventory); 

            gm.CollectedIds = [.. data.CollectedItemIds ?? []];

            GD.Print($"Loaded slot: {slotName}");
        }
    }

    public static string[] GetSaveFiles()
    {
        if (!DirAccess.DirExistsAbsolute(SaveFolder)) return Array.Empty<string>();
        using var dir = DirAccess.Open(SaveFolder);
        return dir.GetFiles().Select(f => f.Replace(".json", "")).ToArray();
    }

    private class SaveData
    {
        public int Gold { get; set; }
        public int ArmorScrap { get; set; }
        public int HarpoonParts { get; set; }
        public float MaxAir { get; set; }
        public float DamageResistance { get; set; }
        public int HarpoonDamage { get; set; }
        public int ArmorLevel { get; set; }
        public int HarpoonLevel { get; set; }
        public List<string> CompletedQuestIds { get; set; }
        public Dictionary<string, int> Inventory { get; set; }
        public List<string> CollectedItemIds { get; set; }
    }
}