using Godot;

namespace Capsula;

/// Projétil elemental (do jogador ou de um selvagem). Some ao bater em parede ou alvo.
public partial class Projectile : Node2D
{
    public Vector2 Velocity;
    public double Damage;
    public bool Crit;
    public string Type = "";
    public bool FromPlayer;
    public Foe Source;
    public float Range = 360;

    private WorldScene _world;
    private float _travelled;
    private Color _c0, _c1;
    private double _t;

    public void Setup(WorldScene world)
    {
        _world = world;
        _c0 = Data.I.TypeColor(Type, 0);
        _c1 = Data.I.TypeColor(Type, 2);
        Rotation = Velocity.Angle();
    }

    public override void _Process(double delta)
    {
        _t += delta;
        var step = Velocity * (float)delta;
        Position += step;
        _travelled += step.Length();
        // a posição do projétil está ~28 px acima do chão; a parede é testada no "pé"
        if (_travelled > Range || _world.Grid.Solid(Position.X, Position.Y + 28)) { Pop(); return; }

        if (FromPlayer)
        {
            var f = _world.FoeAt(Position + new Vector2(0, 28), 30);
            if (f != null) { f.Hit(Damage, Crit, Type, Position - Velocity.Normalized() * 20); Pop(); return; }
        }
        else
        {
            var p = _world.PlayerNode;
            if (p != null && !p.Dead && (p.Position + new Vector2(0, -28)).DistanceTo(Position) < 26)
            {
                double mult = Capsula.Core.Rules.ElementMult(Type, p.Def?.Type ?? "", Data.I.Rules.Adv);
                p.Hurt(Damage * mult, Position - Velocity.Normalized() * 20);
                Pop();
                return;
            }
        }
        QueueRedraw();
    }

    private void Pop()
    {
        _world.Puff(Position + new Vector2(0, 28), _c0, 8);
        QueueFree();
    }

    public override void _Draw()
    {
        float pulse = 1 + 0.15f * Mathf.Sin((float)_t * 30);
        DrawCircle(new Vector2(-10, 0), 5 * pulse, new Color(_c1, 0.35f));
        DrawCircle(Vector2.Zero, 9 * pulse, new Color(_c0, 0.45f));
        DrawCircle(Vector2.Zero, 5, _c1);
        DrawCircle(new Vector2(2, -1), 2, new Color(1, 1, 1, 0.9f));
    }
}
