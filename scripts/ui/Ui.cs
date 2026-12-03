using System;
using Godot;

namespace Capsula;

/// Tema visual (mesma paleta da versão web) e atalhos para montar interface por código.
public static class Ui
{
    public static readonly Color Bg = new("13241c");
    public static readonly Color Panel = new("1b2a22");
    public static readonly Color PanelDark = new("0b0a12");
    public static readonly Color Button = new("2a2440");
    public static readonly Color ButtonHover = new("372f55");
    public static readonly Color Line = new("3b4a3e");
    public static readonly Color Gold = new("d9a441");
    public static readonly Color GoldSoft = new("f2d38a");
    public static readonly Color Text = new("e8e2cf");
    public static readonly Color Soft = new("b9b29c");
    public static readonly Color Red = new("e2566b");
    public static readonly Color Mint = new("7ed6a5");
    public static readonly Color Blue = new("6aa8ff");

    private static Theme _theme;
    private static Font _font;

    public static Font Font => _font ??= GD.Load<FontFile>("res://assets/fonts/DotGothic16-Regular.ttf");

    public static StyleBoxFlat Box(Color bg, Color border, int borderW = 2, int radius = 3, int pad = 10)
    {
        var s = new StyleBoxFlat { BgColor = bg, BorderColor = border };
        s.SetBorderWidthAll(borderW);
        s.SetCornerRadiusAll(radius);
        s.SetContentMarginAll(pad);
        return s;
    }

    public static Theme Theme
    {
        get
        {
            if (_theme != null) return _theme;
            var t = new Theme { DefaultFont = Font, DefaultFontSize = 24 };
            t.SetStylebox("normal", "Button", Box(Button, Line));
            t.SetStylebox("hover", "Button", Box(ButtonHover, Gold));
            t.SetStylebox("pressed", "Button", Box(PanelDark, Gold));
            t.SetStylebox("disabled", "Button", Box(new Color("1d1a2b"), new Color("2b2838")));
            t.SetStylebox("focus", "Button", new StyleBoxEmpty());
            t.SetColor("font_color", "Button", Text);
            t.SetColor("font_hover_color", "Button", GoldSoft);
            t.SetColor("font_pressed_color", "Button", GoldSoft);
            t.SetColor("font_disabled_color", "Button", new Color("6c6780"));
            t.SetStylebox("panel", "PanelContainer", Box(new Color(0.06f, 0.08f, 0.07f, 0.92f), Gold, 2, 4, 14));
            t.SetColor("font_color", "Label", Text);
            t.SetColor("font_outline_color", "Label", new Color(0, 0, 0, 0.85f));
            t.SetConstant("outline_size", "Label", 4);
            t.SetStylebox("background", "ProgressBar", Box(PanelDark, Line, 2, 2, 0));
            t.SetStylebox("fill", "ProgressBar", Box(Mint, Mint, 0, 2, 0));
            t.SetColor("font_color", "ProgressBar", Text);
            t.SetConstant("separation", "VBoxContainer", 8);
            t.SetConstant("separation", "HBoxContainer", 8);
            t.SetConstant("h_separation", "GridContainer", 8);
            t.SetConstant("v_separation", "GridContainer", 8);
            _theme = t;
            return t;
        }
    }

    public static Label Label(string text, int size = 24, Color? color = null, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var l = new Label { Text = text, HorizontalAlignment = align, AutowrapMode = TextServer.AutowrapMode.WordSmart, Theme = Theme };
        l.AddThemeFontSizeOverride("font_size", size);
        if (color.HasValue) l.AddThemeColorOverride("font_color", color.Value);
        return l;
    }

    public static Button Btn(string text, Action onPress, int size = 24, bool primary = false)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 64), FocusMode = Control.FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", size);
        if (primary)
        {
            b.AddThemeStyleboxOverride("normal", Box(new Color("8a5a2b"), GoldSoft));
            b.AddThemeStyleboxOverride("hover", Box(new Color("a36c35"), GoldSoft));
            b.AddThemeColorOverride("font_color", new Color("fff4d6"));
        }
        if (onPress != null) b.Pressed += onPress;
        return b;
    }

    /// Posiciona pelo sistema de âncoras: as margens são relativas ao ponto de âncora do preset,
    /// então funciona em qualquer proporção de tela (9:16, 9:20…).
    public static T Place<T>(T c, Control.LayoutPreset preset, float left, float top, float right, float bottom) where T : Control
    {
        c.SetAnchorsPreset(preset);
        c.OffsetLeft = left; c.OffsetTop = top; c.OffsetRight = right; c.OffsetBottom = bottom;
        return c;
    }

    /// Aviso flutuante com fundo escuro, legível sobre qualquer mapa.
    public static Label ToastLabel()
    {
        var l = Label("", 22, GoldSoft, HorizontalAlignment.Center);
        l.AddThemeStyleboxOverride("normal", Box(new Color(0.03f, 0.04f, 0.04f, 0.86f), new Color(0.85f, 0.64f, 0.25f, 0.7f), 2, 4, 12));
        l.MouseFilter = Control.MouseFilterEnum.Ignore;
        l.Visible = false;
        return l;
    }

    public static ProgressBar Bar(Color fill, double max = 100)
    {
        var p = new ProgressBar { MaxValue = max, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 18) };
        p.AddThemeStyleboxOverride("fill", Box(fill, fill, 0, 2, 0));
        return p;
    }

    public static MarginContainer Margin(Control child, int all)
    {
        var m = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" }) m.AddThemeConstantOverride(side, all);
        m.AddChild(child);
        return m;
    }

    /// Texto que sobe e some (dano, XP, mensagens rápidas) — no mundo ou na tela.
    public static void Float(Node parent, Vector2 pos, string text, Color color, int size = 26, float rise = 46, float time = 0.9f)
    {
        var l = Label(text, size, color, HorizontalAlignment.Center);
        l.AutowrapMode = TextServer.AutowrapMode.Off;
        l.Size = new Vector2(240, 40);
        l.Position = pos - new Vector2(120, 20);
        l.ZIndex = 50;
        l.MouseFilter = Control.MouseFilterEnum.Ignore;
        parent.AddChild(l);
        var tw = l.CreateTween();
        tw.SetParallel(true);
        tw.TweenProperty(l, "position:y", l.Position.Y - rise, time).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(l, "modulate:a", 0.0, time * 0.45).SetDelay(time * 0.55);
        tw.Chain().TweenCallback(Callable.From(l.QueueFree));
    }

    /// Tom do céu pela hora real do aparelho (madrugada azulada, tarde dourada).
    public static Color DayTint(double hour)
    {
        if (hour < 5 || hour >= 20) return new Color(0.55f, 0.6f, 0.85f);
        if (hour < 7) return new Color(0.85f, 0.78f, 0.85f);
        if (hour >= 17.5) return new Color(1.0f, 0.86f, 0.72f);
        return Colors.White;
    }

    public static double Hour()
    {
        var t = Time.GetTimeDictFromSystem();
        return (int)t["hour"] + (int)t["minute"] / 60.0;
    }

    public static bool IsNight(double hour) => hour < 5.5 || hour >= 19.5;
}
