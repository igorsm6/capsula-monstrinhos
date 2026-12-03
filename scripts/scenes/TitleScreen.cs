using Godot;

namespace Capsula;

/// Tela inicial: continuar, novo jogo e escolha do primeiro parceiro.
public partial class TitleScreen : Control
{
    private static readonly (string sp, string role)[] Starters = { ("brasa", "Ofensivo"), ("gota", "Controle"), ("folha", "Natureza") };

    private Control _menu;
    private Control _pick;
    private Label _desc;
    private Button _confirm;
    private string _chosen;
    private bool _confirmReplace;

    public override void _Ready()
    {
        Theme = Ui.Theme;
        SetAnchorsPreset(LayoutPreset.FullRect);

        // fundo: a Vila Lampião, escurecida, com um zoom lento
        var bg = new TextureRect
        {
            Texture = Data.I.Tex("res://assets/areas/a_vila.webp"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
            TextureFilter = TextureFilterEnum.Linear,
        };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);
        bg.PivotOffset = new Vector2(360, 640);
        var tw = bg.CreateTween().SetLoops();
        tw.TweenProperty(bg, "scale", new Vector2(1.08f, 1.08f), 14).SetTrans(Tween.TransitionType.Sine);
        tw.TweenProperty(bg, "scale", Vector2.One, 14).SetTrans(Tween.TransitionType.Sine);
        var shade = new ColorRect { Color = new Color(0.02f, 0.05f, 0.04f, 0.55f), MouseFilter = MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(shade);
        AddChild(Fireflies());

        _menu = BuildMenu();
        AddChild(_menu);
        _pick = BuildPick();
        _pick.Visible = false;
        AddChild(_pick);
    }

    private Control Fireflies()
    {
        var p = new CpuParticles2D
        {
            Amount = 26,
            Lifetime = 7,
            Preprocess = 7,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = new Vector2(380, 660),
            Position = new Vector2(360, 640),
            Direction = new Vector2(0, -1),
            Spread = 180,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 6,
            InitialVelocityMax = 18,
            ScaleAmountMin = 3,
            ScaleAmountMax = 5,
            Color = new Color(1f, 0.92f, 0.55f, 0.85f),
        };
        var holder = new Control { MouseFilter = MouseFilterEnum.Ignore };
        holder.SetAnchorsPreset(LayoutPreset.FullRect);
        holder.AddChild(p);
        return holder;
    }

    private Control BuildMenu()
    {
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(560, 0) };
        center.AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 14);
        panel.AddChild(Ui.Margin(box, 18));

        box.AddChild(Ui.Label("UM RPG DE FANTASIA", 18, Ui.Gold, HorizontalAlignment.Center));
        var icon = new TextureRect
        {
            Texture = Data.I.ItemIcon("cap"),
            CustomMinimumSize = new Vector2(72, 72),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.Nearest,
        };
        box.AddChild(icon);
        box.AddChild(Ui.Label("Cápsula", 64, Ui.GoldSoft, HorizontalAlignment.Center));
        box.AddChild(Ui.Label("Monstrinhos", 36, Ui.Text, HorizontalAlignment.Center));
        box.AddChild(Ui.Label("Cultive raízes. Descubra o mundo.\nEncontre seu companheiro.", 20, Ui.Soft, HorizontalAlignment.Center));
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 10) });

        if (Game.I.HasSave)
        {
            box.AddChild(Ui.Btn("Continuar", () => Router.I.Go("res://scenes/Habitat.tscn"), 28, true));
            box.AddChild(Ui.Btn("Novo jogo", () => ShowPick(true), 24));
        }
        else
        {
            box.AddChild(Ui.Btn("Começar", () => ShowPick(false), 28, true));
        }
        box.AddChild(Ui.Label("Versão Godot · fatia vertical 0.1", 16, Ui.Soft, HorizontalAlignment.Center));
        return center;
    }

    private Control BuildPick()
    {
        var center = new CenterContainer();
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(640, 0) };
        center.AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 14);
        panel.AddChild(Ui.Margin(box, 16));
        box.AddChild(Ui.Label("Escolha seu parceiro", 34, Ui.GoldSoft, HorizontalAlignment.Center));

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 12);
        box.AddChild(row);
        foreach (var (sp, role) in Starters)
        {
            var def = Data.I.Sp(sp);
            var card = new Button { CustomMinimumSize = new Vector2(190, 250), ToggleMode = true, FocusMode = FocusModeEnum.None };
            var inner = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            inner.SetAnchorsPreset(LayoutPreset.FullRect);
            card.AddChild(inner);
            var stage = new Control { CustomMinimumSize = new Vector2(0, 140), MouseFilter = MouseFilterEnum.Ignore };
            var spr = MonsterSprite.Make(sp);
            spr.Scale = new Vector2(2, 2);
            spr.Position = new Vector2(95, 132);
            stage.AddChild(spr);
            inner.AddChild(stage);
            var n = Ui.Label(def?.Name ?? sp, 24, Ui.Text, HorizontalAlignment.Center); n.MouseFilter = MouseFilterEnum.Ignore; inner.AddChild(n);
            var t = Ui.Label($"{def?.Type} · {role}", 18, Ui.Gold, HorizontalAlignment.Center); t.MouseFilter = MouseFilterEnum.Ignore; inner.AddChild(t);
            card.Pressed += () =>
            {
                foreach (var c in row.GetChildren()) if (c is Button other && other != card) other.ButtonPressed = false;
                card.ButtonPressed = true;
                _chosen = sp;
                spr.Play("happy", true);
                _desc.Text = $"{def?.Name} — {def?.Profile.Name}. Ataque básico: {def?.Basic.Name}. {def?.Basic.Desc}";
                _confirm.Disabled = false;
            };
            row.AddChild(card);
        }

        _desc = Ui.Label("Toque num monstrinho para conhecer ele melhor.", 20, Ui.Soft, HorizontalAlignment.Center);
        _desc.CustomMinimumSize = new Vector2(600, 90);
        box.AddChild(_desc);
        var btns = new HBoxContainer();
        var back = Ui.Btn("Voltar", () => { _pick.Visible = false; _menu.Visible = true; });
        back.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirm = Ui.Btn("Escolher", Confirm, 26, true);
        _confirm.Disabled = true;
        _confirm.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        btns.AddChild(back);
        btns.AddChild(_confirm);
        box.AddChild(btns);
        return center;
    }

    private void ShowPick(bool replacing)
    {
        _confirmReplace = replacing;
        _menu.Visible = false;
        _pick.Visible = true;
    }

    private void Confirm()
    {
        if (_chosen == null) return;
        if (_confirmReplace && Game.I.HasSave && _confirm.Text != "Confirmar: apagar o jogo atual")
        {
            _confirm.Text = "Confirmar: apagar o jogo atual";
            return;
        }
        Game.I.NewGame(_chosen);
        Router.I.Go("res://scenes/Habitat.tscn");
    }
}
