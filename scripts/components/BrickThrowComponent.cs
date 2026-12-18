using Godot;
using Mr.BrickAdventures.Autoloads;
using Mr.BrickAdventures.scripts.fx;
using Mr.BrickAdventures.scripts.interfaces;
using Mr.BrickAdventures.scripts.Resources;

namespace Mr.BrickAdventures.scripts.components;

[GlobalClass]
public partial class BrickThrowComponent : SkillComponentBase
{
    [Export] public PackedScene BrickScene { get; set; }
    [Export] public float FireRate { get; set; } = 1.0f;
    [Export] public ThrowInputResource ThrowInputBehavior { get; set; }

    [ExportGroup("Juice")]
    /// <summary>Optional one-shot burst spawned at the player's hand when a brick is thrown.</summary>
    [Export] public PackedScene ThrowFx { get; set; }
    /// <summary>How far in front of the player the throw burst appears, in pixels.</summary>
    [Export] public float ThrowFxDistance { get; set; } = 8f;
    /// <summary>Screen shake trauma (0..1) on throw. Scaled by the charge power.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float ThrowShake { get; set; } = 0.2f;
    /// <summary>Quick squash of the player's graphics on throw. 0 disables it.</summary>
    [Export(PropertyHint.Range, "0,0.5,0.01")] public float ThrowSquash { get; set; } = 0.2f;

    private bool _canThrow = true;
    private Timer _timer;
    private Tween _squashTween;

    public override void _Ready()
    {
        SetupTimer();
        _canThrow = true;
    }

    public override void _ExitTree()
    {
        if (ThrowInputBehavior != null) ThrowInputBehavior.ThrowRequested -= ThrowBrick;
        if (_timer != null)
        {
            _timer.Timeout -= OnTimerTimeout;
            _timer.QueueFree();
        }
    }

    public override void _Input(InputEvent @event)
    {
        ThrowInputBehavior?.ProcessInput(@event);
    }

    public override void _Process(double delta)
    {
        ThrowInputBehavior?.Update(delta);
    }

    private void SetupTimer()
    {
        _timer = new Timer();
        _timer.WaitTime = FireRate;
        _timer.OneShot = false;
        _timer.Autostart = false;
        _timer.Timeout += OnTimerTimeout;
        AddChild(_timer);
    }

    private void OnTimerTimeout()
    {
        _canThrow = true;
    }

    private void ThrowBrick(float powerMultiplier = 1f)
    {
        if (!_canThrow || Player == null || BrickScene == null)
            return;

        var instance = BrickScene.Instantiate<Node2D>();
        var init = instance.GetNodeOrNull<ProjectileInitComponent>("ProjectileInitComponent");

        if (init != null)
        {
            var @params = new ProjectileInitParams()
            {
                Position = Player.GlobalPosition,
                Rotation = Player.Rotation,
                Direction = Player.LastDirection,
                PowerMultiplier = powerMultiplier,
            };

            init.Initialize(@params);
        }

        GetTree().CurrentScene.AddChild(instance);
        _canThrow = false;
        _timer.Start();

        PlayThrowJuice(powerMultiplier);
    }

    private void PlayThrowJuice(float powerMultiplier)
    {
        var facing = Player.LastDirection.X < 0f ? -1f : 1f;

        PixelBurstFx.Spawn(ThrowFx, GetTree().CurrentScene,
            Player.GlobalPosition + new Vector2(facing * ThrowFxDistance, 0f), facing);

        if (ThrowShake > 0f)
            ScreenShake.Shake(ThrowShake * Mathf.Clamp(powerMultiplier, 0.5f, 2f));

        var graphics = Player.GetNodeOrNull<Node2D>("Graphics");
        if (ThrowSquash <= 0f || graphics == null) return;

        _squashTween?.Kill();
        graphics.Scale = new Vector2(1f + ThrowSquash, 1f - ThrowSquash);
        _squashTween = graphics.CreateTween();
        _squashTween.TweenProperty(graphics, "scale", Vector2.One, 0.15f)
            .SetTrans(Tween.TransitionType.Back)
            .SetEase(Tween.EaseType.Out);
    }

    public override void Initialize(Node owner, SkillData data)
    {
        base.Initialize(owner, data);

        ThrowInputBehavior = (ThrowInputResource)ThrowInputBehavior?.Duplicate();

        if (Data.Level > 0 && Data.Upgrades.Count >= Data.Level)
        {
            ApplyUpgrade(Data.Upgrades[Data.Level - 1]);
        }
    }

    public override void Activate()
    {
        if (ThrowInputBehavior != null) ThrowInputBehavior.ThrowRequested += ThrowBrick;
        SetProcessInput(true);
    }

    public override void Deactivate()
    {
        if (ThrowInputBehavior != null) ThrowInputBehavior.ThrowRequested -= ThrowBrick;
    }

    public override void ApplyUpgrade(SkillUpgrade upgrade)
    {
        foreach (var property in upgrade.Properties)
        {
            Set(property.Key, property.Value);
        }
    }
}