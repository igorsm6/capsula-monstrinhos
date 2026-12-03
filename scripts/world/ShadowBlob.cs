using Godot;

namespace Capsula;

/// Sombra oval sob o jogador.
public partial class ShadowBlob : Node2D
{
    public override void _Ready() { ShowBehindParent = true; }
    public override void _Draw()
    {
        DrawSetTransform(new Vector2(0, 2), 0, new Vector2(1, 0.32f));
        DrawCircle(Vector2.Zero, 20, new Color(0, 0, 0, 0.3f));
    }
}
