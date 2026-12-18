using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Mr.BrickAdventures.scripts.components;

[GlobalClass]
public partial class TerrainHitFx : Node
{
    private List<GpuParticles2D> _gpuParticles = [];

    public override void _Ready()
    {
        if (Owner is GpuParticles2D gpuParticle) _gpuParticles.Add(gpuParticle);

        foreach (var child in GetChildren())
        {
            if (child is GpuParticles2D p)
            {
                _gpuParticles.Add(p);
            }
        }
    }

    public void TriggerFx()
    {
        foreach (var fx in _gpuParticles.Where(fx => fx != null))
        {
            fx.Restart();
            fx.Emitting = true;
        }
    }

    /// <summary>
    /// Moves the fx out of its (soon to be freed) parent into <paramref name="newParent"/>, plays it,
    /// and frees it once all particles are done.
    /// </summary>
    public void DetachAndPlay(Node newParent)
    {
        if (newParent == null)
        {
            TriggerFx();
            return;
        }

        var longest = _gpuParticles.Where(fx => fx != null)
            .Select(fx => fx.Lifetime * (1.0 + fx.Randomness))
            .DefaultIfEmpty(0.0)
            .Max();

        Callable.From(() =>
        {
            if (!IsInstanceValid(this)) return;

            if (GetParent() != null) Reparent(newParent);
            else newParent.AddChild(this);

            TriggerFx();

            var timer = new Timer { WaitTime = longest + 0.1, OneShot = true, Autostart = true };
            timer.Timeout += QueueFree;
            AddChild(timer);
        }).CallDeferred();
    }
}
