using Godot;

namespace Capsula;

/// Arbusto de frutinhas: colhe com "Usar" e rebrota depois de um tempo.
public partial class BerryBush : Node2D
{
    public const double RegrowSeconds = 90;
    public bool Ripe => _regrow <= 0;
    private double _regrow;
    private double _t;

    public void Pick() { _regrow = RegrowSeconds; QueueRedraw(); }

    public override void _Process(double delta)
    {
        _t += delta;
        if (_regrow > 0) { _regrow -= delta; if (_regrow <= 0) QueueRedraw(); }
        if (Ripe) QueueRedraw(); // brilho suave nas frutinhas
    }

    public override void _Draw()
    {
        if (!Ripe) return;
        float glow = 0.5f + 0.5f * Mathf.Sin((float)_t * 3);
        var red = new Color("e2445b");
        Vector2[] spots = { new(-12, -26), new(6, -34), new(14, -20), new(-4, -16) };
        foreach (var p in spots)
        {
            DrawCircle(p, 6 + glow, new Color(1, 0.4f, 0.45f, 0.18f));
            DrawRect(new Rect2(p - new Vector2(3, 3), new Vector2(6, 6)), red);
            DrawRect(new Rect2(p - new Vector2(2, 3), new Vector2(2, 2)), new Color(1, 0.8f, 0.8f));
        }
    }
}
