using System;
using System.Collections.Generic;
using System.Linq;
using Capsula.Core;
using Godot;

namespace Capsula;

/// O habitat dentro da cápsula: os monstrinhos vivem aqui e você cuida deles.
public partial class HabitatScene : Node2D
{
    public HabitatSpace Space { get; private set; }
    public int BowlFood { get; private set; } = 2;
    public Vector2 BowlLogical { get; private set; }

    private Node2D _ysort;
    private Camera2D _cam;
    private readonly List<HabitatMonster> _mons = new();
    private HabitatMonster _sel;
    private Bowl _bowl;
    private bool _freeCam;
    private float _dragAccum;
    private bool _dragging;
    private double _saveT = -1;

    // interface
    private TopBar _top;
    private Label _name, _state, _info;
    private ProgressBar _fome, _alegria, _energia, _vida, _xp;
    private Button _berryBtn, _sleepBtn;
    private HBoxContainer _team;
    private Label _toast;
    private double _petCd;

    private static readonly Vector2 ImgSize = new(941, 1672);
    private const float Zoom = 2.0f;

    public override void _Ready()
    {
        if (!Game.I.HasSave) { GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Title.tscn"); return; }
        Space = new HabitatSpace(Data.I.Habitat);
        BuildWorld();
        BuildUi();
        SpawnMonsters();
        Select(Game.I.S.Selected?.Id);
        if (_sel != null) _cam.Position = _sel.Position; // começa já no monstrinho (sem deslizar)
        RefreshUi();
    }

    // ---------- Mundo ----------
    private void BuildWorld()
    {
        var bg = new Sprite2D { Texture = Data.I.Tex("res://assets/habitat/habitat.png"), Centered = false, ZIndex = -10, TextureFilter = TextureFilterEnum.Linear };
        AddChild(bg);
        AddChild(new CanvasModulate { Color = Ui.DayTint(Ui.Hour()) });

        _ysort = new Node2D { YSortEnabled = true };
        AddChild(_ysort);

        // objetos que ficam na frente do monstrinho quando ele passa atrás (árvore, casa, boneco de treino)
        foreach (var (name, r) in Data.I.Habitat.Map.Occ)
        {
            var tex = Data.I.Tex($"res://assets/habitat/o_{name}.png");
            if (tex == null) continue;
            var holder = new Node2D { Position = new Vector2(r[0], r[3]) };
            holder.AddChild(new Sprite2D { Texture = tex, Centered = false, Position = new Vector2(0, r[1] - r[3]), TextureFilter = TextureFilterEnum.Linear });
            _ysort.AddChild(holder);
        }

        // potinho de comida perto do abrigo
        var shelter = Space.Zone("shelter");
        var bp = Space.RandomPoint(new Random(7), "land", shelter?.X ?? 300, (shelter?.Y ?? 300) + 30, 40) ?? (300.0, 330.0);
        BowlLogical = new Vector2((float)bp.Item1, (float)bp.Item2);
        _bowl = new Bowl { Position = BowlLogical * (float)HabitatSpace.Scale };
        _ysort.AddChild(_bowl);
        _bowl.SetFood(BowlFood);

        // vagalumes de noite, folhinhas de dia
        bool night = Ui.IsNight(Ui.Hour());
        AddChild(new CpuParticles2D
        {
            Amount = night ? 30 : 14,
            Lifetime = 8,
            Preprocess = 8,
            Position = ImgSize / 2,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = ImgSize / 2,
            Direction = night ? new Vector2(0, -1) : new Vector2(1, 0.4f),
            Spread = night ? 180 : 25,
            Gravity = night ? Vector2.Zero : new Vector2(0, 6),
            InitialVelocityMin = night ? 4 : 14,
            InitialVelocityMax = night ? 12 : 28,
            AngularVelocityMin = -90,
            AngularVelocityMax = 90,
            ScaleAmountMin = night ? 3 : 4,
            ScaleAmountMax = night ? 5 : 6,
            Color = night ? new Color(1f, 0.93f, 0.5f, 0.9f) : new Color(0.55f, 0.75f, 0.3f, 0.8f),
            ZIndex = 20,
        });

        _cam = new Camera2D
        {
            Zoom = new Vector2(Zoom, Zoom),
            LimitLeft = 0, LimitTop = -60, LimitRight = (int)ImgSize.X, LimitBottom = (int)ImgSize.Y + 190,
            PositionSmoothingEnabled = true,
            PositionSmoothingSpeed = 4,
            Offset = new Vector2(0, 70),
        };
        AddChild(_cam);
        _cam.MakeCurrent();
        _cam.CallDeferred(Camera2D.MethodName.ResetSmoothing);
    }

    private void SpawnMonsters()
    {
        var rng = new Random();
        foreach (var m in Game.I.S.Mons)
        {
            var p = Space.RandomPoint(rng) ?? (240.0, 480.0);
            if (m.Dorme) { var z = Space.Zone("sleep"); var q = Space.RandomPoint(rng, "land", z?.X ?? 233, z?.Y ?? 164, 26); if (q != null) p = q.Value; }
            var hm = new HabitatMonster();
            _ysort.AddChild(hm);
            hm.Setup(this, m, p.Item1, p.Item2);
            _mons.Add(hm);
        }
    }

    public void Select(string id)
    {
        _sel = _mons.FirstOrDefault(h => h.M.Id == id) ?? _mons.FirstOrDefault();
        if (_sel == null) return;
        Game.I.S.Sel = _sel.M.Id;
        foreach (var h in _mons) h.Selected = h == _sel;
        _freeCam = false;
        RefreshUi();
        RebuildTeam();
    }

    // ---------- Potinho ----------
    public bool TakeFood()
    {
        if (BowlFood <= 0) return false;
        BowlFood--;
        _bowl.SetFood(BowlFood);
        return true;
    }

    public void Crumbs(Vector2 at)
    {
        var p = new CpuParticles2D
        {
            Emitting = true, OneShot = true, Amount = 10, Lifetime = 0.7, Explosiveness = 0.8f,
            Position = at, Direction = new Vector2(0, -1), Spread = 70, Gravity = new Vector2(0, 260),
            InitialVelocityMin = 50, InitialVelocityMax = 110, ScaleAmountMin = 3, ScaleAmountMax = 4,
            Color = new Color("e6b36a"), ZIndex = 30,
        };
        AddChild(p);
        GetTree().CreateTimer(1.2).Timeout += p.QueueFree;
    }

    public void SaveSoon() => _saveT = 1.0;

    // ---------- Interface ----------
    private void BuildUi()
    {
        var layer = new CanvasLayer { Layer = 10 };
        AddChild(layer);
        var root = new Control { Theme = Ui.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);

        _top = new TopBar();
        root.AddChild(_top);

        // cartão do monstrinho (canto superior)
        var card = new PanelContainer { Position = new Vector2(12, 76), CustomMinimumSize = new Vector2(330, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        card.AddThemeStyleboxOverride("panel", Ui.Box(new Color(0.04f, 0.04f, 0.07f, 0.82f), new Color(1, 1, 1, 0.25f), 2, 3, 10));
        root.AddChild(card);
        var cb = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        cb.AddThemeConstantOverride("separation", 4);
        card.AddChild(cb);
        _name = Ui.Label("", 26, Ui.Text); cb.AddChild(_name);
        _state = Ui.Label("", 20, Ui.GoldSoft); cb.AddChild(_state);
        cb.AddChild(BarRow("Barriga", _fome = Ui.Bar(new Color("f0a04b"))));
        cb.AddChild(BarRow("Alegria", _alegria = Ui.Bar(new Color("f06292"))));
        cb.AddChild(BarRow("Energia", _energia = Ui.Bar(new Color("5aa9ff"))));
        cb.AddChild(BarRow("Vida", _vida = Ui.Bar(Ui.Mint)));
        cb.AddChild(BarRow("XP", _xp = Ui.Bar(Ui.Gold)));
        _info = Ui.Label("", 16, Ui.Soft); cb.AddChild(_info);

        // painel de baixo
        var bottom = new VBoxContainer();
        bottom.AddThemeConstantOverride("separation", 0);
        bottom.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        bottom.GrowVertical = Control.GrowDirection.Begin;
        root.AddChild(bottom);

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Ui.Box(new Color(0.06f, 0.08f, 0.07f, 0.94f), Ui.Line, 0, 0, 12));
        bottom.AddChild(panel);
        var pv = new VBoxContainer();
        panel.AddChild(pv);

        var teamScroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 92), VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _team = new HBoxContainer();
        teamScroll.AddChild(_team);
        pv.AddChild(teamScroll);

        var grid = new GridContainer { Columns = 3 };
        pv.AddChild(grid);
        grid.AddChild(Act("Encher potinho", FillBowl));
        _berryBtn = Act("Frutinha", Berry); grid.AddChild(_berryBtn);
        grid.AddChild(Act("Carinho", () => Pet(_sel)));
        grid.AddChild(Act("Brincar", () => { if (_sel != null) { _sel.GoPlay(); Toast($"{_sel.M.Nick} foi brincar na clareira."); } }));
        _sleepBtn = Act("Dormir", ToggleSleep); grid.AddChild(_sleepBtn);
        var adv = Act("Aventura", Adventure);
        adv.AddThemeStyleboxOverride("normal", Ui.Box(new Color("a8473f"), new Color("e2566b")));
        adv.AddThemeStyleboxOverride("hover", Ui.Box(new Color("c0554b"), Ui.GoldSoft));
        grid.AddChild(adv);

        var nav = new BottomNav { Current = "habitat", OnAdventure = Adventure, Toast = Toast };
        bottom.AddChild(nav);

        _toast = Ui.ToastLabel();
        Ui.Place(_toast, Control.LayoutPreset.CenterTop, -300, 440, 300, 520);
        _toast.MouseFilter = Control.MouseFilterEnum.Ignore;
        _toast.Visible = false;
        root.AddChild(_toast);
    }

    private static Control BarRow(string label, ProgressBar bar)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var l = Ui.Label(label, 18, Ui.Soft); l.CustomMinimumSize = new Vector2(96, 0); l.AutowrapMode = TextServer.AutowrapMode.Off;
        row.AddChild(l);
        bar.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        bar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        bar.MouseFilter = Control.MouseFilterEnum.Ignore;
        row.AddChild(bar);
        return row;
    }

    private static Button Act(string text, Action a)
    {
        var b = Ui.Btn(text, a, 22);
        b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        b.CustomMinimumSize = new Vector2(220, 66);
        return b;
    }

    private void RebuildTeam()
    {
        foreach (var c in _team.GetChildren()) c.QueueFree();
        foreach (var h in _mons)
        {
            var b = new Button { CustomMinimumSize = new Vector2(84, 84), FocusMode = Control.FocusModeEnum.None, TooltipText = h.M.Nick };
            if (h == _sel) b.AddThemeStyleboxOverride("normal", Ui.Box(new Color("2f3b2c"), Ui.Gold));
            var spr = MonsterSprite.Make(h.M.Sp);
            spr.Position = new Vector2(42, 80);
            spr.Scale = new Vector2(0.9f, 0.9f);
            b.AddChild(spr);
            var lv = Ui.Label("Nv " + h.M.Lv, 14, Ui.GoldSoft); lv.AutowrapMode = TextServer.AutowrapMode.Off; lv.Position = new Vector2(6, 2); lv.MouseFilter = Control.MouseFilterEnum.Ignore;
            b.AddChild(lv);
            string id = h.M.Id;
            b.Pressed += () => Select(id);
            _team.AddChild(b);
        }
        var count = Ui.Label($"{_mons.Count}/{SaveData.MaxTeam}", 20, Ui.Soft);
        count.CustomMinimumSize = new Vector2(70, 84);
        count.VerticalAlignment = VerticalAlignment.Center;
        _team.AddChild(count);
    }

    private void RefreshUi()
    {
        if (_sel == null || _name == null) return;
        var m = _sel.M;
        var def = Data.I.Sp(m.Sp);
        _name.Text = $"{m.Nick}  Nv {m.Lv}";
        _state.Text = _sel.StateText;
        _fome.Value = m.Fome; _alegria.Value = m.Alegria; _energia.Value = m.Energia;
        _vida.MaxValue = Game.I.MaxHp(m); _vida.Value = m.Hp;
        _xp.MaxValue = Rules.XpToNext(m.Lv); _xp.Value = m.Xp;
        _info.Text = $"{def?.Type} · {m.Personality} · {def?.Profile.Name}";
        _berryBtn.Text = $"Frutinha ({Game.I.S.Item("berry")})";
        _berryBtn.Disabled = Game.I.S.Item("berry") <= 0;
        _sleepBtn.Text = m.Dorme ? "Acordar" : "Dormir";
    }

    public void Toast(string text)
    {
        _toast.Text = text;
        _toast.Visible = true;
        _toast.Modulate = Colors.White;
        var tw = _toast.CreateTween();
        tw.TweenInterval(1.8);
        tw.TweenProperty(_toast, "modulate:a", 0.0, 0.5);
        tw.TweenCallback(Callable.From(() => _toast.Visible = false));
    }

    // ---------- Ações ----------
    private void FillBowl()
    {
        BowlFood = 3;
        _bowl.SetFood(BowlFood);
        Toast("Potinho cheio!");
        foreach (var h in _mons.Where(h => h.M.Fome < 70 && !h.M.Dorme)) h.GoEat();
    }

    private void Berry()
    {
        if (_sel == null || !Game.I.S.Spend("berry", 1)) return;
        var m = _sel.M;
        m.Fome = Rules.Clamp01(m.Fome + 15);
        m.Alegria = Rules.Clamp01(m.Alegria + 5);
        m.Hp = Math.Min(Game.I.MaxHp(m), m.Hp + 15);
        _sel.React("happy", "Comeu uma frutinha");
        Ui.Float(_sel, new Vector2(0, -80), "+15 vida", Ui.Mint, 22);
        Game.I.Save();
        RefreshUi();
    }

    private void Pet(HabitatMonster h)
    {
        if (h == null || _petCd > 0) return;
        _petCd = 0.6;
        if (h.M.Dorme) { Toast($"{h.M.Nick} está dormindo. Shhh…"); return; }
        h.M.Alegria = Rules.Clamp01(h.M.Alegria + 12);
        h.React("happy", "Recebendo carinho");
        for (int i = 0; i < 3; i++)
            Ui.Float(h, new Vector2(-20 + i * 20, -70 - i * 8), "♥", new Color("ff7aa2"), 26, 50, 1.0f + i * 0.15f);
        SaveSoon();
        RefreshUi();
    }

    private void ToggleSleep()
    {
        if (_sel == null) return;
        if (_sel.M.Dorme) _sel.WakeUp();
        else { _sel.M.Dorme = true; _sel.GoSleep(); Toast($"{_sel.M.Nick} foi para a toca."); }
        SaveSoon();
        RefreshUi();
    }

    private void Adventure()
    {
        if (_sel == null) return;
        var m = _sel.M;
        if (m.Hp <= 0) { Toast($"{m.Nick} precisa recuperar a vida antes de sair."); return; }
        if (m.Dorme) { Toast($"{m.Nick} está dormindo. Acorde antes de sair."); return; }
        if (m.Energia < 10) { Toast($"{m.Nick} está cansado demais para explorar."); return; }
        Game.I.S.Partner = m.Id;
        var vila = Data.I.Areas["vila"];
        var home = vila.Doors().FirstOrDefault(d => d.kind == "home");
        Game.I.PendingArea = "vila";
        Game.I.PendingAt = home.kind == "home" ? new Vector2((float)home.x, (float)home.y + 40) : null;
        Router.I.Go("res://scenes/World.tscn");
    }

    // ---------- Câmera e toque ----------
    public override void _UnhandledInput(InputEvent e)
    {
        Vector2? pressPos = null, releasePos = null, drag = null;
        // no celular o toque chega como clique emulado; usamos só os eventos de mouse
        if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left) { if (mb.Pressed) pressPos = mb.Position; else releasePos = mb.Position; }
        else if (e is InputEventMouseMotion mm && (mm.ButtonMask & MouseButtonMask.Left) != 0) drag = mm.Relative;

        if (pressPos.HasValue) { _dragAccum = 0; _dragging = false; }
        if (drag.HasValue)
        {
            _dragAccum += drag.Value.Length();
            if (!_dragging && _dragAccum > 14) _dragging = true;
            if (_dragging)
            {
                _freeCam = true;
                _cam.PositionSmoothingEnabled = false;
                _cam.Position -= drag.Value / Zoom;
                ClampCam();
            }
        }
        if (releasePos.HasValue && !_dragging)
        {
            // toque: seleciona/faz carinho no monstrinho tocado
            var world = GetCanvasTransform().AffineInverse() * releasePos.Value;
            var hit = _mons.OrderBy(h => h.Position.DistanceTo(world)).FirstOrDefault(h => h.Position.DistanceTo(world + new Vector2(0, 30)) < 60);
            if (hit != null)
            {
                if (hit == _sel) Pet(hit); else Select(hit.M.Id);
            }
            else if (_freeCam) { _freeCam = false; }
        }
        if (releasePos.HasValue) _dragging = false;
    }

    private void ClampCam()
    {
        var half = GetViewportRect().Size / Zoom / 2;
        _cam.Position = new Vector2(Mathf.Clamp(_cam.Position.X, half.X, ImgSize.X - half.X), Mathf.Clamp(_cam.Position.Y, half.Y - 60, ImgSize.Y + 190 - half.Y));
    }

    public override void _Process(double delta)
    {
        if (_sel == null) return;
        if (_petCd > 0) _petCd -= delta;
        if (!_freeCam)
        {
            _cam.PositionSmoothingEnabled = true;
            _cam.Position = _sel.Position;
        }
        if (_saveT > 0) { _saveT -= delta; if (_saveT <= 0) Game.I.Save(); }
        RefreshUi();
    }
}
