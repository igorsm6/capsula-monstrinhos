using System;
using Godot;

namespace Capsula;

/// Setinha dourada que flutua sobre o monstrinho selecionado.
public partial class SelectMarker : Node2D
{
    private double _t;
    public override void _Process(double delta) { _t += delta; Position = new Vector2(0, -70 + (float)Math.Sin(_t * 4) * 4); QueueRedraw(); }
    public override void _Draw()
    {
        var pts = new[] { new Vector2(-9, -6), new Vector2(9, -6), new Vector2(0, 6) };
        DrawColoredPolygon(pts, Ui.Gold);
        DrawPolyline(new[] { pts[0], pts[1], pts[2], pts[0] }, new Color(0, 0, 0, 0.7f), 2);
    }
}
