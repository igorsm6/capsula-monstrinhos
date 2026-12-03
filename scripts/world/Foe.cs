using System;
using Capsula.Core;
using Godot;

namespace Capsula;

/// Monstrinho selvagem: passeia perto de onde nasceu, persegue quem chega perto,
/// ataca de perto ou à distância (com aviso antes do disparo) e pode ser capturado.
public partial class Foe : Node2D
{
    public string Sp { get; private set; }
    public SpeciesDef Def { get; private set; }
    public int Lv { get; private set; }
    public int Rank { get; private set; }
    public double Hp, MaxHp;
    public bool Dead { get; private set; }
    public bool Capturing;
    public double Stun;

    private WorldScene _world;
    private AreaGrid _grid;
    private MonsterSprite _sprite;
    private Vector2 _home;
    private Vector2? _wander;
    private double _wait, _atkCd = 1.2, _windup, _flash;
    private bool _aggro;
    private bool _ranged;
    private Vector2 _aim;
    private readonly Random _rng = new();

    public double Speed => 80 * (Rank == 2 ? 1.1 : 1);
    public string Label => (Rank > 0 ? Rules.Ranks[Rank].label + " · " : "") + "Nv " + Lv;

    public void Setup(WorldScene world, AreaGrid grid, string sp, int lv, int rank)
    {
        _world = world; _grid = grid; Sp = sp; Lv = lv; Rank = rank;
        Def = Data.I.Sp(sp);
        MaxHp = Hp = Rules.FoeMaxHp(lv, rank);
        _ranged = Def != null && (Def.Type == "água" || Def.Type == "luz" || Def.Type == "sombra" || Def.Type == "gelo");
        _home = Position;
        _sprite = MonsterSprite.Make(sp);
        _sprite.FlipH = true; // olhando para a esquerda por padrão
        if (rank == 1) _sprite.Modulate = new Color(1.1f, 1.05f, 0.85f);
        if (rank == 2) { _sprite.Modulate = new Color(1.2f, 0.85f, 0.85f); _sprite.Scale = new Vector2(1.18f, 1.18f); }
        AddChild(_sprite);
        _wait = _rng.NextDouble() * 2;
    }

    public override void _Draw()
    {
        if (Dead) return;
        // sombra
        DrawSetTransform(new Vector2(0, 2), 0, new Vector2(1, 0.32f));
        DrawCircle(Vector2.Zero, 20, new Color(0, 0, 0, 0.28f));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        // barra de vida + nível
        float w = 52, y = -74;
        DrawRect(new Rect2(-w / 2 - 2, y - 2, w + 4, 9), new Color(0, 0, 0, 0.75f));
        DrawRect(new Rect2(-w / 2, y, (float)(w * Math.Clamp(Hp / MaxHp, 0, 1)), 5), Rank == 2 ? new Color("ff9b5e") : Rank == 1 ? Ui.GoldSoft : Ui.Red);
        var font = Ui.Font;
        DrawString(font, new Vector2(-60, y - 6), Label, HorizontalAlignment.Center, 120, 16, Rank > 0 ? Ui.GoldSoft : Ui.Text);
        // aviso de disparo
        if (_windup > 0) DrawString(font, new Vector2(-10, y - 26), "!", HorizontalAlignment.Center, 20, 30, Ui.Red);
        if (_windup > 0) DrawLine(new Vector2(0, -28), new Vector2(0, -28) + _aim * 120, new Color(1, 0.3f, 0.3f, 0.35f), 3);
    }

    public void Hit(double dmg, bool crit, string atkType, Vector2 from)
    {
        if (Dead) return;
        double mult = Rules.ElementMult(atkType, Def?.Type ?? "", Data.I.Rules.Adv);
        double d = Math.Max(1, Math.Round(dmg * mult));
        Hp -= d;
        _aggro = true;
        _flash = 0.12;
        _windup = 0;
        string txt = (crit ? "Crítico! " : "") + d + (mult > 1 ? " ▲" : mult < 1 ? " ▼" : "");
        _world.Float(Position + new Vector2(0, -90), txt, crit ? Ui.GoldSoft : Colors.White, crit ? 30 : 26);
        var push = (Position - from).Normalized() * 10;
        var (nx, ny) = _grid.Move(Position.X, Position.Y, push.X, push.Y);
        Position = new Vector2((float)nx, (float)ny);
        if (Hp <= 0) Die();
        QueueRedraw();
    }

    private void Die()
    {
        Dead = true;
        _world.FoeDefeated(this);
        var tw = CreateTween();
        tw.TweenProperty(_sprite, "modulate:a", 0.0, 0.35);
        tw.Parallel().TweenProperty(_sprite, "scale", new Vector2(1.3f, 0.4f), 0.35);
        tw.TweenCallback(Callable.From(QueueFree));
    }

    public void Captured()
    {
        Dead = true;
        var tw = CreateTween();
        tw.TweenProperty(this, "scale", new Vector2(0.1f, 0.1f), 0.3).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
        tw.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Process(double delta)
    {
        if (Dead || Capturing) return;
        var p = _world.PlayerNode;
        if (_flash > 0) { _flash -= delta; _sprite.SelfModulate = _flash > 0 ? new Color(3, 3, 3) : Colors.White; }
        if (Stun > 0) { Stun -= delta; QueueRedraw(); return; }
        _atkCd -= delta;

        float dist = p == null || p.Dead ? 9999 : Position.DistanceTo(p.Position);
        if (dist < 170) _aggro = true;
        if (dist > 420) _aggro = false;

        Vector2 dir = Vector2.Zero;
        if (_aggro && p != null && !p.Dead)
        {
            var to = p.Position - Position;
            if (_ranged)
            {
                if (_windup > 0)
                {
                    _windup -= delta;
                    if (_windup <= 0)
                    {
                        _world.SpawnProjectile(Position + new Vector2(0, -28), _aim, 250, Rules.FoeDamage(Lv, Rank), false, Def?.Type ?? "", fromPlayer: false, source: this);
                        _atkCd = 1.8 + _rng.NextDouble();
                    }
                    QueueRedraw();
                    return;
                }
                if (dist < 110) dir = -to.Normalized();          // afasta
                else if (dist > 190) dir = to.Normalized();      // aproxima
                if (_atkCd <= 0 && dist < 260) { _windup = 0.48; _aim = to.Normalized(); }
            }
            else
            {
                if (dist > 26) dir = (to + new Vector2(to.Y, -to.X) * 0.25f).Normalized(); // chega um pouco pela diagonal
                if (dist < 36 && _atkCd <= 0)
                {
                    p.Hurt(Rules.FoeDamage(Lv, Rank) * Rules.ElementMult(Def?.Type ?? "", p.Def?.Type ?? "", Data.I.Rules.Adv), Position);
                    _atkCd = 0.9;
                    var tw = CreateTween();
                    tw.TweenProperty(_sprite, "position", to.Normalized() * 12, 0.07);
                    tw.TweenProperty(_sprite, "position", Vector2.Zero, 0.12);
                }
            }
        }
        else
        {
            _wait -= delta;
            if (_wander == null && _wait <= 0)
            {
                var a = _rng.NextDouble() * Math.PI * 2;
                _wander = _home + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (float)(20 + _rng.NextDouble() * 70);
            }
            if (_wander.HasValue)
            {
                var to = _wander.Value - Position;
                if (to.Length() < 6) { _wander = null; _wait = 1 + _rng.NextDouble() * 3; }
                else dir = to.Normalized() * 0.45f;
            }
        }

        if (dir.LengthSquared() > 0.001f)
        {
            var step = dir * (float)(Speed * delta);
            var (nx, ny) = _grid.Move(Position.X, Position.Y, step.X, step.Y);
            if (Math.Abs(nx - Position.X) < 0.01 && Math.Abs(ny - Position.Y) < 0.01) _wander = null;
            _sprite.Face((float)(nx - Position.X));
            Position = new Vector2((float)nx, (float)ny);
            _sprite.Play("walk");
        }
        else _sprite.Play(_aggro ? "ok" : "ok");
        QueueRedraw();
    }
}
