using Godot;
using Mr.BrickAdventures.Autoloads;
using Mr.BrickAdventures.scripts.fx;

namespace Mr.BrickAdventures.scripts.components;

[GlobalClass]
public partial class BulletComponent : Node
{
    [Export] public Area2D Area { get; set; }
    [Export] public TerrainHitFx TerrainHitFx { get; set; }
    [Export] public Sprite2D BulletSprite { get; set; }

    [ExportGroup("Juice")]
    /// <summary>Optional one-shot burst spawned where the bullet hits anything.</summary>
    [Export] public PackedScene ImpactFx { get; set; }
    /// <summary>Used to mirror the impact burst so it sprays back toward where the bullet came from.</summary>
    [Export] public LaunchComponent LaunchComponent { get; set; }
    /// <summary>Screen shake trauma (0..1) when hitting terrain.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float TerrainHitShake { get; set; }
    /// <summary>Screen shake trauma (0..1) when hitting a body that is not terrain, e.g. an enemy.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float BodyHitShake { get; set; }

    private bool _hit;

    public override void _Ready()
    {
        Area.BodyEntered += OnBodyEntered; 
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_hit) return;
        _hit = true;

        var isTerrain = body is TileMapLayer;
        PlayImpactFx(isTerrain ? TerrainHitShake : BodyHitShake);

        if (isTerrain)
        {
            if (BulletSprite != null)
            {
                BulletSprite.Visible = false;
            }
            
            PlayTerrainHitFx();
            return;
        }
        
        Owner.QueueFree();
     }

    private void OnAreaEntered(Area2D area)
    {
        Owner.QueueFree();
    }

    private void PlayImpactFx(float shake)
    {
        if (shake > 0f) ScreenShake.Shake(shake);

        if (ImpactFx == null || Owner is not Node2D root) return;

        var facing = LaunchComponent != null && LaunchComponent.InitialDirection.X < 0f ? -1f : 1f;
        var position = root.GlobalPosition;
        var scene = ImpactFx;
        var parent = GetTree().CurrentScene;
        // Deferred: we are inside a physics callback, adding nodes here can be refused.
        Callable.From(() =>
        {
            if (IsInstanceValid(parent)) PixelBurstFx.Spawn(scene, parent, position, facing);
        }).CallDeferred();
    }

    private void PlayTerrainHitFx()
    {
        if (TerrainHitFx == null) return;

        // The fx is a child of the bullet, which is freed right below. Move it out first,
        // otherwise the particles are deleted before they get a chance to show.
        TerrainHitFx.DetachAndPlay(GetTree().CurrentScene);
        
        Owner.QueueFree();
    }
}
