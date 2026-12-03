using System;
using System.Collections.Generic;
using System.Linq;
using Capsula.Core;
using Godot;

namespace Capsula;

/// Exploração: as 10 áreas pintadas, com colisão, saídas, moradores, arbustos, selvagens, combate e captura.
public partial class WorldScene : Node2D
{
    public AreaGrid Grid { get; private set; }
    public AreaDef Area { get; private set; }
    public Player PlayerNode { get; private set; }

    private Node2D _ysort;
    private Camera2D _cam;
    private readonly List<Foe> _foes = new();
    private readonly List<Interactable> _things = new();
    private readonly Random _rng = new();
    private double _spawnT = 1.5, _shake, _exitLock = 0.6, _saveT = 5;
    private bool _leaving;
    private const float Zoom = 1.25f;
    private const int MaxFoes = 5;
    // painel de baixo ≈ 388 px de tela e barra de cima ≈ 64 px; com zoom 1,25:
    private const int DeckWorld = 310;      // altura do painel em unidades do mundo
    private const float CamOffset = 130;    // centraliza o jogador na faixa visível

    // interface
    private TopBar _top;
    private VirtualJoystick _stick;
    private ProgressBar _hp, _mp;
    private Label _hpText, _mpText, _areaLabel, _prompt, _toast, _nameLabel;
    private Button _capBtn, _potBtn;
    private PanelContainer _dialog;
    private Label _dialogName, _dialogText;
    private Interactable _near;
    private Button _useBtn;

    private sealed class Interactable
    {
        public string Kind = "";   // npc, bush, home, heal, fire
        public Vector2 Pos;
        public NpcDef Npc;
        public Node2D Node;
    }

    public override void _Ready()
    {
        if (!Game.I.HasSave) { GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, "res://scenes/Title.tscn"); return; }
        string key = Data.I.Areas.ContainsKey(Game.I.PendingArea) ? Game.I.PendingArea : "vila";
        Area = Data.I.Areas[key];
        Grid = Data.I.Grid(key);
        Game.I.S.Area = key;
        if (!Game.I.S.Seen.Contains(key)) Game.I.S.Seen.Add(key);

        BuildMap();
        SpawnPlayer();
        BuildUi();
        ShowAreaName();
    }

    // ---------- Mapa ----------
    private void BuildMap()
    {
        AddChild(new Sprite2D { Texture = Data.I.Tex($"res://assets/areas/a_{Area.Id}.webp"), Centered = false, ZIndex = -10, TextureFilter = TextureFilterEnum.Linear });
        double hour = Ui.Hour();
        bool night = Ui.IsNight(hour);
        AddChild(new CanvasModulate { Color = Ui.DayTint(hour) });

        _ysort = new Node2D { YSortEnabled = true };
        AddChild(_ysort);

        // partes do cenário que ficam na frente (copas, pontes): recortes a_<área>_o<i>.webp
        for (int i = 0; i < Area.Occ.Count; i++)
        {
            var tex = Data.I.Tex($"res://assets/areas/a_{Area.Id}_o{i}.webp");
            if (tex == null) continue;
            var o = Area.Occ[i];
            var holder = new Node2D { Position = new Vector2(o.B[0], o.Base) };
            holder.AddChild(new Sprite2D { Texture = tex, Centered = false, Position = new Vector2(0, o.B[1] - o.Base), TextureFilter = TextureFilterEnum.Linear });
            _ysort.AddChild(holder);
        }

        // moradores
        foreach (var n in Area.Npcs())
        {
            var prop = AnimatedProp.Atlas(n.Sprite, 4, 3, 2f);
            prop.Position = new Vector2((float)n.X, (float)n.Y);
            _ysort.AddChild(prop);
            var tag = Ui.Label(n.Name, 16, Ui.GoldSoft, HorizontalAlignment.Center);
            tag.AutowrapMode = TextServer.AutowrapMode.Off;
            tag.Size = new Vector2(200, 24);
            tag.Position = new Vector2(-100, -92);
            prop.AddChild(tag);
            _things.Add(new Interactable { Kind = "npc", Pos = prop.Position, Npc = n, Node = prop });
        }

        // fogueiras
        var fireTex = Data.I.Tex("res://assets/fx/fire_strip.webp");
        foreach (var f in Area.Fires)
        {
            if (fireTex == null) break;
            var fire = AnimatedProp.Strip(fireTex, 9, 10, 0.55f);
            fire.Position = new Vector2(f[0], f[1] + 12);
            _ysort.AddChild(fire);
            _things.Add(new Interactable { Kind = "fire", Pos = fire.Position, Node = fire });
            AddLight(fire.Position + new Vector2(0, -30), 150, new Color(1f, 0.6f, 0.25f), night ? 1.1f : 0.45f, flicker: true);
        }

        // arbustos de frutinha
        foreach (var b in Area.Bushes)
        {
            var bush = new BerryBush { Position = new Vector2(b[0], b[1]) };
            _ysort.AddChild(bush);
            _things.Add(new Interactable { Kind = "bush", Pos = bush.Position, Node = bush });
        }

        // portas (casa vermelha = volta pra cápsula, abrigo = cura)
        foreach (var (x, y, kind) in Area.Doors())
        {
            var mark = new DoorMark { Kind = kind, Position = new Vector2((float)x, (float)y) };
            _ysort.AddChild(mark);
            _things.Add(new Interactable { Kind = kind == "heal" ? "heal" : "home", Pos = mark.Position, Node = mark });
        }

        // portais
        foreach (var e in Area.Exits.Where(e => e.Portal == 1 && e.To != null))
        {
            var portal = new PortalFx { Position = new Vector2((float)e.CenterX, (float)e.CenterY) };
            AddChild(portal);
        }

        // luzes da noite (postes e janelas)
        if (night)
            foreach (var (x, y, r, kind) in Area.Lights())
                AddLight(new Vector2((float)x, (float)y), (float)r * 2.2f, kind == "win" ? new Color(1f, 0.8f, 0.45f) : new Color(1f, 0.75f, 0.4f), 0.9f, flicker: kind != "win");
    }

    private void AddLight(Vector2 pos, float radius, Color color, float energy, bool flicker)
    {
        var grad = new Gradient();
        grad.SetColor(0, new Color(1, 1, 1, 1));
        grad.SetColor(1, new Color(1, 1, 1, 0));
        var tex = new GradientTexture2D { Gradient = grad, Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f) };
        var light = new PointLight2D { Texture = tex, Position = pos, Color = color, Energy = energy, TextureScale = radius / 64f, BlendMode = Light2D.BlendModeEnum.Add };
        AddChild(light);
        if (flicker)
        {
            var tw = light.CreateTween().SetLoops();
            tw.TweenProperty(light, "energy", energy * 0.8f, 0.18 + _rng.NextDouble() * 0.2);
            tw.TweenProperty(light, "energy", energy, 0.2 + _rng.NextDouble() * 0.2);
        }
    }

    private void SpawnPlayer()
    {
        var m = Game.I.S.PartnerMon;
        Vector2 at = Game.I.PendingAt ?? (Area.Spawn != null ? new Vector2(Area.Spawn[0], Area.Spawn[1]) : new Vector2(627, 627));
        Game.I.PendingAt = null;
        // chega fora de qualquer saída, para não voltar sem querer
        var free = Grid.NearestFree(at.X, at.Y, (x, y) => !Area.Exits.Any(e => x > e.R[0] - 24 && x < e.R[2] + 24 && y > e.R[1] - 24 && y < e.R[3] + 24));
        PlayerNode = new Player { Position = new Vector2((float)free.x, (float)free.y) };
        _ysort.AddChild(PlayerNode);
        PlayerNode.Setup(this, Grid, m);
        PlayerNode.AddChild(new ShadowBlob());

        _cam = new Camera2D
        {
            Zoom = new Vector2(Zoom, Zoom),
            // a câmera passa um pouco das bordas: em cima fica a barra de status e embaixo os controles,
            // então o monstrinho precisa de folga para nunca ficar escondido atrás deles
            LimitLeft = 0, LimitTop = -150, LimitRight = (int)Grid.Size, LimitBottom = (int)Grid.Size + DeckWorld,
            PositionSmoothingEnabled = true, PositionSmoothingSpeed = 6,
        };
        PlayerNode.AddChild(_cam);
        _cam.MakeCurrent();
        _cam.Offset = new Vector2(0, CamOffset);
        _cam.CallDeferred(Camera2D.MethodName.ResetSmoothing);

        // folhinhas ao vento presas na câmera
        _cam.AddChild(new CpuParticles2D
        {
            Amount = 16, Lifetime = 7, Preprocess = 7,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle, EmissionRectExtents = new Vector2(330, 520),
            Direction = new Vector2(1, 0.35f), Spread = 20, Gravity = new Vector2(0, 5),
            InitialVelocityMin = 16, InitialVelocityMax = 34, AngularVelocityMin = -120, AngularVelocityMax = 120,
            ScaleAmountMin = 3, ScaleAmountMax = 5, Color = new Color(0.6f, 0.78f, 0.32f, 0.75f), ZIndex = 40,
            LocalCoords = false,
        });
    }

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

        // vida e energia (canto superior esquerdo)
        var stats = new VBoxContainer { Position = new Vector2(12, 74), CustomMinimumSize = new Vector2(300, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        stats.AddThemeConstantOverride("separation", 4);
        root.AddChild(stats);
        _nameLabel = Ui.Label($"{PlayerNode.M.Nick}  Nv {PlayerNode.M.Lv}", 22, Ui.Text);
        stats.AddChild(_nameLabel);
        stats.AddChild(StatRow(_hp = Ui.Bar(Ui.Red), _hpText = Ui.Label("", 16, Ui.Text)));
        stats.AddChild(StatRow(_mp = Ui.Bar(Ui.Blue), _mpText = Ui.Label("", 16, Ui.Text)));

        _areaLabel = Ui.Label("", 18, Ui.GoldSoft, HorizontalAlignment.Right);
        Ui.Place(_areaLabel, Control.LayoutPreset.TopRight, -372, 74, -12, 134);
        _areaLabel.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(_areaLabel);

        // controles
        var bottom = new VBoxContainer();
        bottom.AddThemeConstantOverride("separation", 0);
        bottom.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        bottom.GrowVertical = Control.GrowDirection.Begin;
        bottom.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(bottom);

        // painel de controle opaco (estilo console): a folga da câmera fica escondida atrás dele
        var deck = new PanelContainer();
        deck.AddThemeStyleboxOverride("panel", Ui.Box(new Color("0e1512"), Ui.Line, 0, 0, 0));
        bottom.AddChild(deck);
        var controls = new HBoxContainer { CustomMinimumSize = new Vector2(0, 300), MouseFilter = Control.MouseFilterEnum.Ignore };
        deck.AddChild(controls);
        _stick = new VirtualJoystick { CustomMinimumSize = new Vector2(330, 300) };
        controls.AddChild(_stick);
        controls.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var pad = new GridContainer { Columns = 2, SizeFlagsVertical = Control.SizeFlags.ShrinkEnd };
        var padBox = Ui.Margin(pad, 12);
        padBox.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        padBox.MouseFilter = Control.MouseFilterEnum.Ignore;
        controls.AddChild(padBox);
        _potBtn = RoundBtn("Poção", UsePotion, new Color("6b2a3a"));
        _capBtn = RoundBtn("Cápsula", ThrowCapsule, new Color("2a3f6b"));
        pad.AddChild(_potBtn);
        pad.AddChild(_capBtn);
        pad.AddChild(RoundBtn("Esquiva", () => PlayerNode.TryDodge(Input.GetVector("move_left", "move_right", "move_up", "move_down") + _stick.Value), new Color("2f4a3a")));
        var atk = RoundBtn("Atacar", () => PlayerNode.Attack(AutoAim()), new Color("8a3a2a"));
        atk.CustomMinimumSize = new Vector2(150, 120);
        pad.AddChild(atk);

        var nav = new BottomNav { Current = "world", Toast = Toast };
        bottom.AddChild(nav);

        _prompt = Ui.Label("", 20, Ui.GoldSoft, HorizontalAlignment.Center);
        Ui.Place(_prompt, Control.LayoutPreset.CenterBottom, -220, -500, 220, -464);
        _prompt.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(_prompt);
        var usar = Ui.Btn("Usar (E)", Interact, 20);
        _useBtn = usar;
        Ui.Place(usar, Control.LayoutPreset.CenterBottom, -95, -458, 95, -400);
        root.AddChild(usar);

        _toast = Ui.ToastLabel();
        Ui.Place(_toast, Control.LayoutPreset.CenterTop, -320, 200, 320, 300);
        _toast.MouseFilter = Control.MouseFilterEnum.Ignore;
        _toast.Visible = false;
        root.AddChild(_toast);

        _dialog = new PanelContainer { Visible = false };
        Ui.Place(_dialog, Control.LayoutPreset.CenterBottom, -330, -700, 330, -520);
        var db = new VBoxContainer();
        _dialog.AddChild(db);
        _dialogName = Ui.Label("", 22, Ui.Gold); db.AddChild(_dialogName);
        _dialogText = Ui.Label("", 22, Ui.Text); _dialogText.CustomMinimumSize = new Vector2(620, 0); db.AddChild(_dialogText);
        db.AddChild(Ui.Btn("Fechar", () => _dialog.Visible = false, 20));
        root.AddChild(_dialog);
    }

    private static Control StatRow(ProgressBar bar, Label text)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bar.CustomMinimumSize = new Vector2(200, 20);
        bar.MouseFilter = Control.MouseFilterEnum.Ignore;
        row.AddChild(bar);
        text.AutowrapMode = TextServer.AutowrapMode.Off;
        row.AddChild(text);
        return row;
    }

    private static Button RoundBtn(string text, Action a, Color bg)
    {
        var b = Ui.Btn(text, a, 20);
        b.CustomMinimumSize = new Vector2(150, 96);
        b.AddThemeStyleboxOverride("normal", Ui.Box(new Color(bg, 0.82f), new Color(1, 1, 1, 0.35f), 2, 40));
        b.AddThemeStyleboxOverride("hover", Ui.Box(new Color(bg.Lightened(0.15f), 0.9f), Ui.GoldSoft, 2, 40));
        b.AddThemeStyleboxOverride("pressed", Ui.Box(new Color(bg.Darkened(0.3f), 0.95f), Ui.GoldSoft, 2, 40));
        return b;
    }

    private async void ShowAreaName()
    {
        var lv = Area.Lv != null && !Area.Safe ? $"Nível {Area.Lv[0]}–{Area.Lv[1]}" : "Área segura";
        _areaLabel.Text = $"{Area.Name}\n{lv}";
        Toast(Area.Hint, 4.5);
        await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);
    }

    public void Toast(string text) => Toast(text, 2.4);
    public void Toast(string text, double secs)
    {
        _toast.Text = text;
        _toast.Visible = true;
        _toast.Modulate = Colors.White;
        var tw = _toast.CreateTween();
        tw.TweenInterval(secs);
        tw.TweenProperty(_toast, "modulate:a", 0.0, 0.5);
        tw.TweenCallback(Callable.From(() => _toast.Visible = false));
    }

    // ---------- Efeitos ----------
    public void Float(Vector2 at, string text, Color color, int size = 26) => Ui.Float(this, at, text, color, size, 50, 0.9f);

    public void Puff(Vector2 at, Color color, int amount)
    {
        var p = new CpuParticles2D
        {
            Emitting = true, OneShot = true, Amount = amount, Lifetime = 0.45, Explosiveness = 0.9f, Position = at,
            Direction = new Vector2(0, -1), Spread = 180, Gravity = Vector2.Zero, InitialVelocityMin = 40, InitialVelocityMax = 110,
            ScaleAmountMin = 3, ScaleAmountMax = 6, Color = color, ZIndex = 30,
        };
        AddChild(p);
        GetTree().CreateTimer(0.8).Timeout += p.QueueFree;
    }

    public void Shake(double amount) => _shake = Math.Max(_shake, amount);

    // ---------- Combate ----------
    public Foe FoeAt(Vector2 pos, float radius) =>
        _foes.Where(f => !f.Dead && !f.Capturing && f.Position.DistanceTo(pos) < radius).OrderBy(f => f.Position.DistanceTo(pos)).FirstOrDefault();

    public Vector2 AutoAim()
    {
        var target = _foes.Where(f => !f.Dead && !f.Capturing && f.Position.DistanceTo(PlayerNode.Position) < 320)
                          .OrderBy(f => f.Position.DistanceTo(PlayerNode.Position)).FirstOrDefault();
        return target != null ? (target.Position - PlayerNode.Position).Normalized() : PlayerNode.Facing;
    }

    public void SpawnProjectile(Vector2 from, Vector2 dir, float speed, double dmg, bool crit, string type, bool fromPlayer, Foe source = null)
    {
        var p = new Projectile { Position = from, Velocity = dir.Normalized() * speed, Damage = dmg, Crit = crit, Type = type, FromPlayer = fromPlayer, Source = source, ZIndex = 5 };
        AddChild(p);
        p.Setup(this);
    }

    public void MeleeArc(Player p, Vector2 aim, double dmg, bool crit, string type)
    {
        var swoosh = new SwooshFx { Position = p.Position + new Vector2(0, -26), Rotation = aim.Angle(), Tint = Data.I.TypeColor(type, 1), ZIndex = 6 };
        AddChild(swoosh);
        foreach (var f in _foes.Where(f => !f.Dead && !f.Capturing).ToList())
        {
            var to = f.Position - p.Position;
            if (to.Length() < 84 && to.Normalized().Dot(aim) > 0.25f) f.Hit(dmg, crit, type, p.Position);
        }
    }

    public void FoeDefeated(Foe f)
    {
        _foes.Remove(f);
        var s = Game.I.S;
        var m = PlayerNode.M;
        int xp = Rules.FoeXp(f.Lv, f.Rank);
        int gold = Rules.FoeGold(f.Lv, _rng);
        s.Add("gold", gold);
        int ups = Rules.GainXp(m, xp, PlayerNode.Def);
        Float(f.Position + new Vector2(0, -120), $"+{xp} XP  +{gold} moedas", Ui.GoldSoft, 22);
        if (_rng.NextDouble() < 0.18) { s.Add("berry", 1); Float(f.Position + new Vector2(0, -150), "+1 frutinha", Ui.Mint, 20); }
        if (f.Rank > 0 && _rng.NextDouble() < 0.5) { s.Add("pot", 1); Float(f.Position + new Vector2(0, -175), "+1 poção", new Color("ff8fa3"), 20); }
        Puff(f.Position + new Vector2(0, -20), Data.I.TypeColor(f.Def?.Type, 0), 14);
        if (ups > 0)
        {
            Toast($"{m.Nick} subiu para o nível {m.Lv}!");
            Puff(PlayerNode.Position + new Vector2(0, -30), Ui.GoldSoft, 24);
            _nameLabel.Text = $"{m.Nick}  Nv {m.Lv}";
        }
        _saveT = Math.Min(_saveT, 1);
    }

    public async void PlayerFainted()
    {
        if (_leaving) return;
        _leaving = true;
        var m = PlayerNode.M;
        Toast($"{m.Nick} desmaiou! Voltando para a cápsula…", 2);
        PlayerNode.Sprite.Play("sad", true);
        await ToSignal(GetTree().CreateTimer(1.6), SceneTreeTimer.SignalName.Timeout);
        m.Hp = Math.Max(1, Math.Round(PlayerNode.MaxHp * 0.3));
        m.Alegria = Rules.Clamp01(m.Alegria - 10);
        Router.I.Go("res://scenes/Habitat.tscn");
    }

    // ---------- Selvagens ----------
    private void SpawnFoes(double delta)
    {
        if (Area.Safe || Area.Lv == null) return;
        _spawnT -= delta;
        if (_spawnT > 0 || _foes.Count >= MaxFoes) return;
        _spawnT = 2.5 + _rng.NextDouble() * 2;
        var pool = (Area.Pool == "H" ? Data.I.Rules.HPool : Data.I.Rules.GPool).Where(sp => Data.I.Sheets.ContainsKey(sp)).ToList();
        if (pool.Count == 0) return;
        for (int tries = 0; tries < 40; tries++)
        {
            double a = _rng.NextDouble() * Math.PI * 2, d = 260 + _rng.NextDouble() * 260;
            double x = PlayerNode.Position.X + Math.Cos(a) * d, y = PlayerNode.Position.Y + Math.Sin(a) * d;
            if (!Grid.IsGrass(x, y) || !Grid.CanStand(x, y)) continue;
            if (Area.Exits.Any(e => x > e.R[0] - 60 && x < e.R[2] + 60 && y > e.R[1] - 60 && y < e.R[3] + 60)) continue;
            string sp = pool[_rng.Next(pool.Count)];
            int lv = _rng.Next(Area.Lv[0], Area.Lv[1] + 1);
            int rank = Rules.RollRank(_rng.NextDouble());
            var f = new Foe { Position = new Vector2((float)x, (float)y) };
            _ysort.AddChild(f);
            f.Setup(this, Grid, sp, lv, rank);
            _foes.Add(f);
            if (!Game.I.S.Seen.Contains(sp)) Game.I.S.Seen.Add(sp);
            Puff(f.Position + new Vector2(0, -10), new Color(0.6f, 0.85f, 0.4f, 0.8f), 10);
            return;
        }
    }

    /// Usado pelo teste automático: cria um selvagem num ponto livre perto de pos.
    public Foe DebugSpawnFoe(string sp, int lv, Vector2 pos)
    {
        var free = Grid.NearestFree(pos.X, pos.Y);
        var f = new Foe { Position = new Vector2((float)free.x, (float)free.y) };
        _ysort.AddChild(f);
        f.Setup(this, Grid, sp, lv, 0);
        _foes.Add(f);
        return f;
    }

    // ---------- Captura ----------
    public async void ThrowCapsule()
    {
        var s = Game.I.S;
        if (PlayerNode.Dead) return;
        if (s.Item("cap") <= 0) { Toast("Sem cápsulas. Compre mais na vila (em breve) ou derrote selvagens raros."); return; }
        var target = _foes.Where(f => !f.Dead && !f.Capturing && f.Position.DistanceTo(PlayerNode.Position) < 240)
                          .OrderBy(f => f.Position.DistanceTo(PlayerNode.Position)).FirstOrDefault();
        if (target == null) { Toast("Chegue mais perto de um selvagem para jogar a cápsula."); return; }
        if (s.Mons.Count >= SaveData.MaxTeam) { Toast($"Equipe cheia ({SaveData.MaxTeam}). Libere espaço antes de capturar."); return; }
        s.Spend("cap", 1);
        target.Capturing = true;

        // cápsula voa em arco até o alvo
        var cap = new Sprite2D { Texture = Data.I.ItemIcon("cap"), Scale = new Vector2(2, 2), Position = PlayerNode.Position + new Vector2(0, -40), ZIndex = 20, TextureFilter = TextureFilterEnum.Nearest };
        AddChild(cap);
        var end = target.Position + new Vector2(0, -24);
        var mid = (cap.Position + end) / 2 + new Vector2(0, -90);
        var tw = CreateTween();
        tw.TweenMethod(Callable.From<float>(k =>
        {
            cap.Position = (1 - k) * (1 - k) * (PlayerNode.Position + new Vector2(0, -40)) + 2 * (1 - k) * k * mid + k * k * end;
            cap.Rotation = k * 8;
        }), 0f, 1f, 0.42);
        await ToSignal(tw, Tween.SignalName.Finished);
        target.Visible = false;
        Puff(end, new Color(1, 1, 1, 0.9f), 12);

        double chance = Rules.CaptureChance(target.Hp, target.MaxHp, target.Rank, target.Stun > 0);
        bool ok = _rng.NextDouble() < chance;
        int shakes = ok ? 3 : 1 + _rng.Next(2);
        for (int i = 0; i < shakes; i++)
        {
            var sh = CreateTween();
            sh.TweenProperty(cap, "rotation", 0.5, 0.12);
            sh.TweenProperty(cap, "rotation", -0.5, 0.18);
            sh.TweenProperty(cap, "rotation", 0.0, 0.12);
            await ToSignal(sh, Tween.SignalName.Finished);
            await ToSignal(GetTree().CreateTimer(0.25), SceneTreeTimer.SignalName.Timeout);
        }

        if (!IsInstanceValid(target)) { cap.QueueFree(); return; }
        if (ok)
        {
            var m = s.NewMonster(target.Sp, target.Def?.Name ?? target.Sp, target.Lv, _rng);
            m.Hp = Math.Max(1, Math.Round(Game.I.MaxHp(m) * 0.5));
            s.Mons.Add(m);
            if (!s.Caught.Contains(target.Sp)) s.Caught.Add(target.Sp);
            _foes.Remove(target);
            target.Captured();
            Puff(end, Ui.GoldSoft, 26);
            Toast($"{m.Nick} foi capturado! Ele já está no habitat.");
            Game.I.Save();
            var fly = CreateTween();
            fly.TweenProperty(cap, "modulate:a", 0.0, 0.5).SetDelay(0.4);
            fly.TweenCallback(Callable.From(cap.QueueFree));
        }
        else
        {
            target.Visible = true;
            target.Capturing = false;
            Puff(end, new Color(1, 0.4f, 0.4f), 10);
            Toast($"{target.Def?.Name} escapou! ({Math.Round(chance * 100)}% de chance) Enfraqueça mais antes de tentar.");
            cap.QueueFree();
        }
    }

    private void UsePotion()
    {
        var s = Game.I.S;
        if (PlayerNode.Dead) return;
        if (PlayerNode.M.Hp >= PlayerNode.MaxHp) { Toast("A vida já está cheia."); return; }
        if (!s.Spend("pot", 1)) { Toast("Sem poções."); return; }
        PlayerNode.Heal(PlayerNode.MaxHp * 0.4);
        Puff(PlayerNode.Position + new Vector2(0, -30), new Color("ff8fa3"), 12);
    }

    // ---------- Interações ----------
    private void UpdateNearest()
    {
        _near = _things.Where(t => t.Pos.DistanceTo(PlayerNode.Position) < 78)
                       .OrderBy(t => t.Pos.DistanceTo(PlayerNode.Position)).FirstOrDefault();
        _useBtn.Visible = _near != null;
        if (_near == null) { _prompt.Text = ""; return; }
        _prompt.Text = _near.Kind switch
        {
            "npc" => $"Conversar com {_near.Npc.Name}",
            "bush" => ((BerryBush)_near.Node).Ripe ? "Colher frutinha" : "O arbusto ainda está brotando",
            "home" => "Voltar para a cápsula",
            "heal" => "Abrigo: curar a equipe",
            "fire" => "Descansar na fogueira",
            _ => "",
        };
    }

    private void Interact()
    {
        if (_near == null || PlayerNode.Dead) return;
        var s = Game.I.S;
        switch (_near.Kind)
        {
            case "npc":
                _dialogName.Text = _near.Npc.Name;
                _dialogText.Text = _near.Npc.Line;
                _dialog.Visible = true;
                break;
            case "bush":
                var bush = (BerryBush)_near.Node;
                if (!bush.Ripe) { Toast("Volte daqui a pouco, as frutinhas ainda estão crescendo."); break; }
                bush.Pick();
                s.Add("berry", 1);
                Float(bush.Position + new Vector2(0, -60), "+1 frutinha", Ui.Mint, 22);
                break;
            case "home":
                Router.I.Go("res://scenes/Habitat.tscn");
                break;
            case "heal":
                foreach (var m in s.Mons) m.Hp = Game.I.MaxHp(m);
                PlayerNode.Mp = PlayerNode.MaxMp;
                Puff(PlayerNode.Position + new Vector2(0, -30), Ui.Mint, 20);
                Toast("Toda a equipe foi curada no Abrigo.");
                Game.I.Save();
                break;
            case "fire":
                PlayerNode.Heal(PlayerNode.MaxHp * 0.25);
                PlayerNode.M.Energia = Rules.Clamp01(PlayerNode.M.Energia + 10);
                Toast("Um descanso rápido perto do fogo.");
                break;
        }
    }

    // ---------- Saídas ----------
    private void CheckExits(double delta)
    {
        if (_leaving) return;
        if (_exitLock > 0) { _exitLock -= delta; return; }
        var p = PlayerNode.Position;
        foreach (var e in Area.Exits)
        {
            if (!(p.X > e.R[0] - 8 && p.X < e.R[2] + 8 && p.Y > e.R[1] - 8 && p.Y < e.R[3] + 8)) continue;
            if (e.To == null || !Data.I.Areas.ContainsKey(e.To))
            {
                if (!string.IsNullOrEmpty(e.Msg)) Toast(e.Msg);
                _exitLock = 2;
                return;
            }
            _leaving = true;
            Game.I.PendingArea = e.To;
            Game.I.PendingAt = e.At != null ? new Vector2(e.At[0], e.At[1]) : null;
            Router.I.Go("res://scenes/World.tscn");
            return;
        }
    }

    // ---------- Laço ----------
    public override void _UnhandledInput(InputEvent e)
    {
        if (PlayerNode == null || _leaving) return;
        // toque/clique no cenário: ataca na direção tocada (o toque chega como clique emulado)
        Vector2? at = null;
        if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left) at = mb.Position;
        if (at.HasValue)
        {
            var world = GetCanvasTransform().AffineInverse() * at.Value;
            PlayerNode.Attack((world - (PlayerNode.Position + new Vector2(0, -28))).Normalized());
        }
    }

    public override void _Process(double delta)
    {
        if (PlayerNode == null) return;
        var input = Input.GetVector("move_left", "move_right", "move_up", "move_down") + _stick.Value;
        if (_dialog.Visible || Router.I.Busy) input = Vector2.Zero;
        if (!_leaving) PlayerNode.Move(input, delta);

        if (!_dialog.Visible && !_leaving)
        {
            if (Input.IsActionJustPressed("attack")) PlayerNode.Attack(AutoAim());
            if (Input.IsActionJustPressed("dodge")) PlayerNode.TryDodge(input);
            if (Input.IsActionJustPressed("capture")) ThrowCapsule();
            if (Input.IsActionJustPressed("interact")) Interact();
            if (Input.IsActionJustPressed("potion")) UsePotion();
        }
        else if (_dialog.Visible && Input.IsActionJustPressed("interact")) _dialog.Visible = false;

        SpawnFoes(delta);
        UpdateNearest();
        CheckExits(delta);

        // câmera: tremida
        if (_shake > 0)
        {
            _shake = Math.Max(0, _shake - delta * 30);
            _cam.Offset = new Vector2((float)((_rng.NextDouble() - 0.5) * _shake * 2), (float)((_rng.NextDouble() - 0.5) * _shake * 2)) + new Vector2(0, CamOffset);
        }
        else _cam.Offset = new Vector2(0, CamOffset);

        // HUD
        var m = PlayerNode.M;
        _hp.MaxValue = PlayerNode.MaxHp; _hp.Value = m.Hp; _hpText.Text = $"{Math.Ceiling(m.Hp)}/{PlayerNode.MaxHp}";
        _mp.MaxValue = PlayerNode.MaxMp; _mp.Value = PlayerNode.Mp; _mpText.Text = $"{Math.Floor(PlayerNode.Mp)}/{PlayerNode.MaxMp}";
        _capBtn.Text = $"Cápsula\n{Game.I.S.Item("cap")}";
        _potBtn.Text = $"Poção\n{Game.I.S.Item("pot")}";

        _saveT -= delta;
        if (_saveT <= 0) { _saveT = 8; Game.I.Save(); }
    }
}
