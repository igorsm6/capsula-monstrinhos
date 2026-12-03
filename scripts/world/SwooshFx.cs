using Godot;

namespace Capsula;

/// Rastro do golpe em arco (ataque de perto).
public partial class SwooshFx : Node2D
{
    public Color Tint = Colors.White;
    private double _t;
    private const double Life = 0.22;
    public override void _Process(double delta) { _t += delta; if (_t >= Life) QueueFree(); else QueueRedraw(); }
    public override void _Draw()
    {
        float k = (float)(_t / Life);
        float a = 1 - k;
        DrawArc(Vector2.Zero, 46 + k * 18, -1.1f, 1.1f, 20, new Color(Tint, a), 10 * a + 2);
        DrawArc(Vector2.Zero, 38 + k * 14, -0.9f, 0.9f, 16, new Color(1, 1, 1, a * 0.8f), 3);
    }
}
