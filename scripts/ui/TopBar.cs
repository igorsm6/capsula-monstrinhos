using Godot;

namespace Capsula;

/// Barra do topo: moedas, frutinhas, cápsulas, poções e relógio.
public partial class TopBar : PanelContainer
{
    private readonly Label _gold = new(), _berry = new(), _cap = new(), _pot = new(), _clock = new();
    private double _t;

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Ui.Box(new Color(0.04f, 0.05f, 0.05f, 0.88f), Ui.Line, 0, 0, 8));
        SetAnchorsPreset(LayoutPreset.TopWide);
        CustomMinimumSize = new Vector2(0, 64);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 18);
        AddChild(row);
        Add(row, "gold", _gold);
        Add(row, "berry", _berry);
        Add(row, "cap", _cap);
        Add(row, "pot", _pot);
        var spacer = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        row.AddChild(spacer);
        _clock.AddThemeFontSizeOverride("font_size", 20);
        _clock.AddThemeColorOverride("font_color", Ui.Soft);
        _clock.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(_clock);
        Refresh();
    }

    private static void Add(HBoxContainer row, string item, Label label)
    {
        var icon = new TextureRect
        {
            Texture = Data.I.ItemIcon(item == "pot" ? "berry" : item),
            CustomMinimumSize = new Vector2(36, 36),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
        };
        if (item == "pot") icon.Modulate = new Color(1f, 0.55f, 0.6f);
        row.AddChild(icon);
        label.AddThemeFontSizeOverride("font_size", 24);
        label.AddThemeColorOverride("font_color", item == "gold" ? Ui.GoldSoft : Ui.Text);
        label.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(label);
    }

    public void Refresh()
    {
        var s = Game.I.S;
        if (s == null) return;
        _gold.Text = s.Item("gold").ToString();
        _berry.Text = s.Item("berry").ToString();
        _cap.Text = s.Item("cap").ToString();
        _pot.Text = s.Item("pot").ToString();
        double h = Ui.Hour();
        string phase = h < 5 ? "Madrugada" : h < 12 ? "Manhã" : h < 18 ? "Tarde" : "Noite";
        _clock.Text = $"{(int)h:00}:{(int)((h % 1) * 60):00} · {phase}";
    }

    public override void _Process(double delta)
    {
        _t += delta;
        if (_t > 0.5) { _t = 0; Refresh(); }
    }
}
