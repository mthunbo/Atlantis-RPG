using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class UIManager : CanvasLayer
{
    [Export] public string StartScenePath = "res://scenes/HubSub.tscn";
    
    [ExportGroup("Menu References")]
    [Export] public Control StartMenu;
    [Export] public Control HUD;
    [Export] public Control PauseMenu;

    [ExportGroup("HUD Value Labels")]
    [Export] public TextureProgressBar HealthBar; 
    [Export] public Label GoldValueLabel;
    [Export] public Label WeaponValueLabel;
    [Export] public Label ArmorValueLabel;
    [Export] public Label QuestTitleLabel;
    [Export] public Label QuestDescLabel;

    [ExportGroup("Button Labels (Tactile)")]
    [Export] public Label StartButtonLabel;
    [Export] public Label ExitButtonLabel;
    [Export] public Label ResumeButtonLabel;
    [Export] public Label PauseExitButtonLabel;
    [Export] public Label LoadButtonLabel;
    [Export] public float ClickOffset = 2.0f;

    [ExportGroup("Workbench References")]
    [Export] public Control WorkbenchUI;
    [Export] public Label W_WeaponLevel;
    [Export] public Label W_WeaponCost;
    [Export] public Label W_ArmorLevel;
    [Export] public Label W_ArmorCost;
    [Export] public BaseButton WeaponUpgradeButton;
    [Export] public BaseButton ArmorUpgradeButton;
    [Export] public BaseButton CloseButton;

    [ExportGroup("Power Plant Status UI")]
    [Export] public Control PowerPlantUI;
    [Export] public Label PowerPlantMessageLabel;

    [ExportGroup("Save/Load System")]
    [Export] public Control SaveLoadPanel;
    [Export] public PackedScene SaveSlotButtonPrefab;
    [Export] public VBoxContainer SlotListContainer;
    [Export] public Label MenuTitleLabel;

    private GameManager _gm;
    private QuestManager _qm;
    private InventoryManager _inv;
    private bool _isSavingMode = false;

    // ==========================================
    // CORE ENGINE OVERRIDES
    // ==========================================
    public override void _Ready()
    {
        _gm = GetNodeOrNull<GameManager>("/root/GameManager");
        _qm = GetNodeOrNull<QuestManager>("/root/QuestManager");
        _inv = GetNodeOrNull<InventoryManager>("/root/InventoryManager");

        if (_gm == null) GD.PushError("UIManager: GameManager Autoload missing!");
        if (_qm == null) GD.PushError("UIManager: QuestManager Autoload missing!");
        if (_inv == null) GD.PushError("UIManager: InventoryManager Autoload missing!");

        StartMenu.Visible = true;
        HUD.Visible = false;
        SaveLoadPanel.Visible = false;
        PauseMenu.Visible = false;
        if (PauseMenu != null) PauseMenu.Visible = false;
        if (PowerPlantUI != null) PowerPlantUI.Visible = false;
        if (WorkbenchUI != null) WorkbenchUI.Visible = false;
        if (SaveLoadPanel != null) SaveLoadPanel.Visible = false;
        
        GetTree().Paused = true;
    }

    public override void _Process(double delta)
    {
        if (HUD != null && HUD.Visible)
        {
            HealthBar.Value = _gm.Health;
            GoldValueLabel.Text = _gm.Gold.ToString();
            WeaponValueLabel.Text = _gm.HarpoonLevel.ToString();
            ArmorValueLabel.Text = _gm.ArmorLevel.ToString();
            
            var activeQuest = _qm.ActiveQuests.FirstOrDefault();
            if (activeQuest != null)
            {
                QuestTitleLabel.Text = activeQuest.Title;
                if (activeQuest.ID == "main_power_quest")
                {
                    int displayCores = Math.Min(activeQuest.CurrentValue, 3);
                    QuestDescLabel.Text = $"{activeQuest.Description} (Cores: {displayCores}/3)";
                }
                else if (activeQuest.ID == "zombie_hunt")
                {
                    QuestDescLabel.Text = $"{activeQuest.Description} (Kills: {activeQuest.CurrentValue}/5)";
                }
                else QuestDescLabel.Text = activeQuest.Description;
            }
            else
            {
                QuestTitleLabel.Text = "Objective";
                QuestDescLabel.Text = _qm.CurrentObjective;
            }
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel") && !StartMenu.Visible && !SaveLoadPanel.Visible)
        {
            GetTree().Paused = !GetTree().Paused;
            PauseMenu.Visible = GetTree().Paused;
        }
    }

    // ==========================================
    // MENU & SAVE/LOAD LOGIC
    // ==========================================
    public void OnloadMenuRequested()
    {
        _isSavingMode = false;
        OpenSaveLoadMenu();
    }

    public void OnSaveMenuRequested() 
    {
        _isSavingMode = true;
        OpenSaveLoadMenu();
    }

    public void OpenSaveLoadMenu()
    {
        if (_isSavingMode) MenuTitleLabel.Text = "SAVE GAME";
        else MenuTitleLabel.Text = "LOAD GAME";
        
        SaveLoadPanel.Visible = true;
        StartMenu.Visible = false;
        if (PauseMenu != null) PauseMenu.Visible = false;

        foreach (Node child in SlotListContainer.GetChildren()) child.QueueFree();

        string[] files = SaveManager.GetSaveFiles();

        if (_isSavingMode)
        {
            var newBtn = SaveSlotButtonPrefab.Instantiate<TextureButton>();
            var label = newBtn.GetNodeOrNull<Label>("Label");
            if (label != null) label.Text = "++ CREATE NEW SAVE ++";
            
            newBtn.Pressed += () => CreateNewSaveSlot();
            SlotListContainer.AddChild(newBtn);
        }

        foreach (string fileName in files)
        {
            var btn = SaveSlotButtonPrefab.Instantiate<TextureButton>();
            var label = btn.GetNodeOrNull<Label>("Label");
            if (label != null) label.Text = fileName;
            
            btn.Pressed += () => {
                if (_isSavingMode) OverwriteSaveSlot(fileName);
                else OnSaveSlotSelected(fileName);
            };
            
            SlotListContainer.AddChild(btn);
        }

        if (!_isSavingMode && files.Length == 0)
        {
            Label noneLabel = new() { Text = "No Save Data Found", HorizontalAlignment = HorizontalAlignment.Center };
            SlotListContainer.AddChild(noneLabel);
        }
    }

    private void CreateNewSaveSlot()
    {
        string newName = $"save_{DateTime.Now:yyyyMMdd_HHmm}";
        SaveManager.SaveGame(newName, _gm, _qm, _inv);
        _gm.CurrentSaveSlot = newName;
        OpenSaveLoadMenu();
    }

    private void OverwriteSaveSlot(string slotName)
    {
        SaveManager.SaveGame(slotName, _gm, _qm, _inv);
        _gm.CurrentSaveSlot = slotName;
        OnCloseLoadMenuPressed();
    }

    private void OnSaveSlotSelected(string slotName)
    {
        SaveManager.LoadGame(slotName, _gm, _qm, _inv);
        _gm.CurrentSaveSlot = slotName;
        
        SaveLoadPanel.Visible = false;
        StartMenu.Visible = false;
        HUD.Visible = true;
        GetTree().Paused = false;
        _gm.ChangeScene(StartScenePath);
    }

    public void OnCloseLoadMenuPressed()
    {
        SaveLoadPanel.Visible = false;
        if (HUD.Visible) PauseMenu.Visible = true;
        else StartMenu.Visible = true;
    }

    // ==========================================
    // GAMEPLAY BUTTONS
    // ==========================================
    public void OnStartButtonPressed()
    {
        string[] files = SaveManager.GetSaveFiles();
        _gm.CurrentSaveSlot = $"save_{files.Length + 1}";

        _gm.ResetStats();
        _qm.ResetQuests();
        _inv.ResetInventory();

        StartMenu.Visible = false;
        HUD.Visible = true;
        GetTree().Paused = false;    
        _gm.ChangeScene(StartScenePath);
        _qm.AcceptQuest("explore_atlantis", "The Lost City", "Explore Atlantis", 1);
    }

    public void OnExitButtonPressed() 
    { 
        if (_gm.CurrentSaveSlot != null) SaveManager.SaveGame(_gm.CurrentSaveSlot, _gm, _qm, _inv); 
        GetTree().Quit(); 
    }

    public void OnResumeButtonPressed() 
    { 
        PauseMenu.Visible = false; 
        GetTree().Paused = false; 
    }

    // ==========================================
    // WORKBENCH & POWER PLANT
    // ==========================================
    public void OpenPowerPlantStatus(string message)
    {
        PowerPlantMessageLabel.Text = message;
        PowerPlantUI.Visible = true;
        GetTree().Paused = true;
    }

    public void OnClosePowerPlantPressed() { PowerPlantUI.Visible = false; GetTree().Paused = false; }

    public void OpenWorkbench() { WorkbenchUI.Visible = true; GetTree().Paused = true; UpdateWorkbenchDisplay(); }

    public void OnCloseWorkbenchPressed() { WorkbenchUI.Visible = false; GetTree().Paused = false; }

    private void UpdateWorkbenchDisplay()
    {
        W_WeaponLevel.Text = $"Harpoon Lvl: {_gm.HarpoonLevel}";
        W_ArmorLevel.Text = $"Armor Lvl: {_gm.ArmorLevel}";
        int wCost = GameManager.GetUpgradeCost(_gm.HarpoonLevel);
        int aCost = GameManager.GetUpgradeCost(_gm.ArmorLevel);
        W_WeaponCost.Text = $"Cost: {wCost} Gold";
        W_ArmorCost.Text = $"Cost: {aCost} Gold";
        WeaponUpgradeButton.Disabled = (_gm.Gold < wCost);
        ArmorUpgradeButton.Disabled = (_gm.Gold < aCost);
    }

    public void OnUpgradeWeaponPressed() { if (_gm.TryUpgradeHarpoon()) UpdateWorkbenchDisplay(); }
    public void OnUpgradeArmorPressed() { if (_gm.TryUpgradeArmor()) UpdateWorkbenchDisplay(); }

    // ==========================================
    // TACTILE BUTTON EFFECTS
    // ==========================================
    public void OnStartButtonDown() => ShiftText(StartButtonLabel, ClickOffset);
    public void OnStartButtonUp() => ShiftText(StartButtonLabel, -ClickOffset);
    public void OnExitButtonDown() => ShiftText(ExitButtonLabel, ClickOffset);
    public void OnExitButtonUp() => ShiftText(ExitButtonLabel, -ClickOffset);
    public void OnResumeButtonDown() => ShiftText(ResumeButtonLabel, ClickOffset);
    public void OnResumeButtonUp() => ShiftText(ResumeButtonLabel, -ClickOffset);
    public void OnPauseExitButtonDown() => ShiftText(PauseExitButtonLabel, ClickOffset);
    public void OnPauseExitButtonUp() => ShiftText(PauseExitButtonLabel, -ClickOffset);
    public void OnLoadButtonDown() => ShiftText(LoadButtonLabel, ClickOffset);
    public void OnLoadButtonUp() => ShiftText(LoadButtonLabel, -ClickOffset);

    private void ShiftText(Label label, float yOffset)
    {
        if (label != null) { Vector2 pos = label.Position; pos.Y += yOffset; label.Position = pos; }
    }
}