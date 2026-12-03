using Godot;

namespace Capsula;

/// Potinho de comida desenhado em pixel art simples (0 a 3 porções).
public partial class Bowl : Node2D
{
    private int _food;

    public void SetFood(int n) { _food = Mathf.Clamp(n, 0, 3); QueueRedraw(); }

    public override void _Draw()
    {
        // sombra
        DrawSetTransform(new Vector2(0, 4), 0, new Vector2(1, 0.35f));
        DrawCircle(Vector2.Zero, 20, new Color(0, 0, 0, 0.3f));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        // tigela
        DrawRect(new Rect2(-18, -10, 36, 12), new Color("6b4a8a"));
        DrawRect(new Rect2(-16, -8, 32, 2), new Color("8d68b0"));
        DrawRect(new Rect2(-14, 2, 28, 4), new Color("4c3366"));
        // ração
        var colors = new[] { new Color("e6b36a"), new Color("c98a45"), new Color("f2cf8a") };
        for (int i = 0; i < _food * 4; i++)
        {
            float x = -12 + (i * 7) % 24;
            float y = -12 - (i / 4) * 3 - (i % 2);
            DrawRect(new Rect2(x, y, 4, 4), colors[i % 3]);
        }
    }
}
