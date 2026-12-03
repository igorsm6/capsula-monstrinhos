using Godot;

namespace Capsula;

/// Círculo azul girando nos portais entre regiões.
public partial class PortalFx : Node2D
{
    private double _t;
    public override void _Process(double delta) { _t += delta; QueueRedraw(); }
    public override void _Draw()
    {
        float t = (float)_t;
        DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.45f));
        DrawCircle(Vector2.Zero, 30, new Color(0.3f, 0.6f, 1f, 0.18f));
        for (int i = 0; i < 3; i++)
            DrawArc(Vector2.Zero, 18 + i * 7, t * (1.5f + i) + i, t * (1.5f + i) + i + 3.6f, 24, new Color(0.55f, 0.8f, 1f, 0.75f - i * 0.2f), 3);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        for (int i = 0; i < 5; i++)
        {
            float k = (t * 0.6f + i / 5f) % 1f;
            DrawCircle(new Vector2(Mathf.Sin(i * 2.1f) * 16, -k * 50), 2.5f * (1 - k), new Color(0.7f, 0.9f, 1f, 1 - k));
        }
    }
}
