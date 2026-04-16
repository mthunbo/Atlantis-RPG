using Godot;
using System;
using System.Collections.Generic;

public partial class InventoryManager : Node
{
    private Dictionary<string, int> _items = new Dictionary<string, int>();

    [Signal] public delegate void InventoryChangedEventHandler(string itemId, int count);

    public void AddItem(string itemId, int amount = 1)
    {
        if (_items.ContainsKey(itemId))
            _items[itemId] += amount;
        else
            _items[itemId] = amount;

        GD.Print($"Inventory: Added {amount} of {itemId}. Total: {_items[itemId]}");
        EmitSignal(SignalName.InventoryChanged, itemId, _items[itemId]);
        
        var qm = GetNodeOrNull<QuestManager>("/root/QuestManager");
        qm?.UpdateQuestProgressFromInventory(itemId, _items[itemId]);
    }

    public int GetItemCount(string itemId)
    {
        return _items.TryGetValue(itemId, out int count) ? count : 0;
    }

    public bool RemoveItem(string itemId, int amount = 1)
    {
        if (GetItemCount(itemId) >= amount)
        {
            _items[itemId] -= amount;
            EmitSignal(SignalName.InventoryChanged, itemId, _items[itemId]);
            return true;
        }
        return false;
    }

	public void ResetInventory()
	{
    	_items.Clear();
	}

    public Dictionary<string, int> GetRawInventory() => _items;
    public void LoadInventory(Dictionary<string, int> data) => _items = data ?? new Dictionary<string, int>();
}