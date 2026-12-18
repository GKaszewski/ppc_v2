using Godot;

namespace Mr.BrickAdventures.Autoloads;

/// <summary>
/// Trauma based screen shake. Call <see cref="AddTrauma"/> with a value in 0..1;
/// offset scales linearly with trauma (0.2 is about a 1px kick, 1.0 is <see cref="MaxOffset"/>).
/// Works on top of PhantomCameraHost: it runs after the host and only touches Camera2D.Offset,
/// rounded to whole pixels so the shake stays crisp at low resolution.
/// </summary>
public partial class ScreenShake : Node
{
    public static ScreenShake Instance { get; private set; }

    /// <summary>Max offset in pixels at full trauma.</summary>
    [Export] public float MaxOffset { get; set; } = 5f;
    /// <summary>How much trauma is removed per second.</summary>
    [Export] public float Decay { get; set; } = 2.5f;

    /// <summary>Global multiplier (0 disables shake). Handy for a future accessibility setting.</summary>
    public float Intensity { get; set; } = 1f;

    private readonly RandomNumberGenerator _rng = new();
    private float _trauma;
    private Camera2D _camera;
    private Vector2 _applied = Vector2.Zero;
    private Vector2 _expected = Vector2.Zero;

    public override void _EnterTree()
    {
        Instance = this;
        // PhantomCameraHost runs at priority 300 and resets the offset; we must run after it.
        // Cameras here use physics interpolation, so the shake is applied on physics ticks.
        ProcessPriority = 1000;
        ProcessPhysicsPriority = 1000;
        _rng.Randomize();
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
    }

    public static void Shake(float trauma) => Instance?.AddTrauma(trauma);

    public void AddTrauma(float amount)
    {
        _trauma = Mathf.Clamp(_trauma + amount, 0f, 1f);
    }

    public override void _PhysicsProcess(double delta)
    {
        var camera = GetViewport()?.GetCamera2D();

        if (camera != _camera)
        {
            RemoveApplied();
            _camera = camera;
        }

        if (_camera == null)
        {
            _trauma = 0f;
            return;
        }

        RemoveApplied();

        if (_trauma <= 0f) return;

        // Classic retro shake: a fresh random whole-pixel offset every frame.
        var amount = _trauma * MaxOffset * Intensity;
        var offset = new Vector2(_rng.RandfRange(-1f, 1f), _rng.RandfRange(-1f, 1f)) * amount;

        _applied = offset.Round();
        _camera.Offset += _applied;
        _expected = _camera.Offset;

        _trauma = Mathf.Max(0f, _trauma - Decay * (float)delta);
    }

    private void RemoveApplied()
    {
        if (_applied == Vector2.Zero) return;

        // Only undo our offset if nobody else (e.g. PhantomCameraHost) reset it since last frame.
        if (IsInstanceValid(_camera) && _camera.Offset == _expected)
            _camera.Offset -= _applied;

        _applied = Vector2.Zero;
    }
}
