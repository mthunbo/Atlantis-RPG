using Godot;

public partial class AudioManager : Node
{
    [Export] public AudioStream PowerCorePickup;
	[Export] public AudioStream PlayerDeath;

    private AudioStreamPlayer2D _sfxPlayer;

    public override void _Ready()
    {
        _sfxPlayer = GetNode<AudioStreamPlayer2D>("SFXPlayer");
    }

	public void PlayPlayerDeath()
	{
		if (PlayerDeath != null)
		{
			_sfxPlayer.Stream = PlayerDeath;
			_sfxPlayer.PitchScale= (float)GD.RandRange(0.8, 1.2);
			_sfxPlayer.Play();
		}
	}
	public void PlayPowerCorePickup()
	{
    	if (_sfxPlayer != null && PowerCorePickup != null)
    	{
        	_sfxPlayer.Stream = PowerCorePickup;
	        _sfxPlayer.Play();
    	}
    	else
    	{
	        if (_sfxPlayer == null) GD.PrintErr("AudioManager: _sfxPlayer node is missing!");
    	    if (PowerCorePickup == null) GD.PrintErr("AudioManager: Pickup sound file is not assigned in Inspector!");
    	}
	}
}