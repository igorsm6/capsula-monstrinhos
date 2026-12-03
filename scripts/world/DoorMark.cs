using Godot;

namespace Capsula;

/// Marcador discreto nas portas: casa da cápsula (dourado) ou abrigo (verde).
public partial class DoorMark : Node2D
{
    public string Kind = "home";
    private double _t;
    public override void _Process(double delta) { _t += delta; QueueRedraw(); }
    public override void _Draw()
    {
        var c = Kind == "heal" ? new Color("7ed6a5") : new Color("f2d38a");
        float a = 0.35f + 0.25f * Mathf.Sin((float)_t * 2.5f);
        DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.4f));
        DrawArc(Vector2.Zero, 26, 0, Mathf.Tau, 32, new Color(c, a), 3);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        var arrow = new[] { new Vector2(-7, -40), new Vector2(7, -40), new Vector2(0, -30) };
        DrawColoredPolygon(arrow, new Color(c, 0.4f + a));
    }
}
