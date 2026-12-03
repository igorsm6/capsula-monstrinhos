using System;
using Godot;

namespace Capsula;

/// Navegação de baixo: Habitat · Fazenda · Aventura.
public partial class BottomNav : PanelContainer
{
    public string Current = "habitat";
    public Action OnAdventure;
    public Action<string> Toast;

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Ui.Box(new Color(0.05f, 0.07f, 0.06f, 0.96f), Ui.Line, 0, 0, 8));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        AddChild(row);
        row.AddChild(Tab("Habitat", "habitat", () => { if (Current != "habitat") Router.I.Go("res://scenes/Habitat.tscn"); }));
        row.AddChild(Tab("Fazenda", "farm", () => Toast?.Invoke("A fazenda chega na próxima etapa da migração.")));
        row.AddChild(Tab("Aventura", "world", () => { if (Current != "world") OnAdventure?.Invoke(); }));
    }

    private Button Tab(string text, string id, Action press)
    {
        var b = Ui.Btn(text, press, 22);
        b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        b.CustomMinimumSize = new Vector2(0, 72);
        if (id == Current)
        {
            b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("2f3b2c"), Ui.Gold));
            b.AddThemeColorOverride("font_color", Ui.GoldSoft);
        }
        if (id == "farm") b.Modulate = new Color(1, 1, 1, 0.55f);
        return b;
    }
}
