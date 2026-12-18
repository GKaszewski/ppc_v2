using Godot;

namespace Mr.BrickAdventures.scripts.fx;

/// <summary>
/// Fire-and-forget particle burst. Put it on a GPUParticles2D root (children particles are triggered too),
/// spawn it with <see cref="Spawn"/> and it frees itself once every particle is gone.
/// </summary>
[GlobalClass]
public partial class PixelBurstFx : GpuParticles2D
{
    public static PixelBurstFx Spawn(PackedScene scene, Node parent, Vector2 globalPosition, float facing = 1f)
    {
        if (scene == null || parent == null) return null;

        var fx = scene.Instantiate<PixelBurstFx>();
        parent.AddChild(fx);
        fx.GlobalPosition = globalPosition.Round();
        // Mirror instead of rotate so gravity keeps pulling down and squares stay axis aligned.
        if (facing < 0f) fx.Scale = new Vector2(-1f, 1f);
        return fx;
    }

    public override void _Ready()
    {
        var longest = 0.0;

        foreach (var particles in GetEmitters())
        {
            particles.OneShot = true;
            particles.Restart();
            particles.Emitting = true;
            longest = Mathf.Max(longest, particles.Lifetime * (1.0 + particles.Randomness));
        }

        // A child timer dies with us, so a scene change before it fires is harmless.
        var timer = new Timer { WaitTime = longest + 0.1, OneShot = true, Autostart = true };
        timer.Timeout += QueueFree;
        AddChild(timer);
    }

    private System.Collections.Generic.IEnumerable<GpuParticles2D> GetEmitters()
    {
        yield return this;
        foreach (var child in GetChildren())
        {
            if (child is GpuParticles2D p) yield return p;
        }
    }
}
