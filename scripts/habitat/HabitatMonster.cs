using System;
using Capsula.Core;
using Godot;

namespace Capsula;

/// Um monstrinho vivendo no habitat. Coordenadas internas são lógicas (470 × 836);
/// a posição do nó fica em pixels da imagem (× HabitatSpace.Scale).
public partial class HabitatMonster : Node2D
{
    public MonsterData M { get; private set; }
    public MonsterSprite Sprite { get; private set; }
    public string StateText { get; private set; } = "Passeando";

    private HabitatScene _scene;
    private HabitatSpace _space;
    private string _moveMode;
    private double _lx, _ly;              // posição lógica
    private double? _tx, _ty;             // alvo lógico
    private string _goal = "";            // o que fazer ao chegar
    private double _wait;                 // tempo parado
    private double _actT;                 // duração da ação atual
    private double _zzz;
    private readonly Random _rng = new();
    private Node2D _marker;

    private static readonly string[] SwimTypes = { "água", "gelo" };

    public void Setup(HabitatScene scene, MonsterData m, double x, double y)
    {
        _scene = scene;
        _space = scene.Space;
        M = m;
        var def = Data.I.Sp(m.Sp);
        _moveMode = def != null && Array.IndexOf(SwimTypes, def.Type) >= 0 ? "both" : "land";
        _lx = x; _ly = y;
        Sprite = MonsterSprite.Make(m.Sp);
        AddChild(Sprite);
        _marker = new SelectMarker { Position = new Vector2(0, -70), Visible = false };
        AddChild(_marker);
        Sync();
        _wait = 0.5 + _rng.NextDouble() * 2;
    }

    public bool Selected { set => _marker.Visible = value; }
    public Vector2 LogicalPos => new((float)_lx, (float)_ly);

    private void Sync() => Position = new Vector2((float)(_lx * HabitatSpace.Scale), (float)(_ly * HabitatSpace.Scale));

    // ---------- Ordens vindas dos botões ----------
    public void GoEat() { var b = _scene.BowlLogical; GoTo(b.X + 14, b.Y + 4, "eat", "Indo comer"); }
    public void GoPlay() { var z = _space.Zone("play"); if (z != null) GoNear(z.X, z.Y, 40, "play", "Indo brincar"); }
    public void GoSleep() { var z = _space.Zone("sleep"); if (z != null) GoNear(z.X, z.Y, 26, "sleep", "Indo dormir"); }
    public void WakeUp() { M.Dorme = false; _goal = ""; _actT = 0; StateText = "Acordou"; Sprite.Play("happy", true); _wait = 1.5; }

    public void React(string mood, string text)
    {
        Sprite.Play(mood, true);
        StateText = text;
        _wait = Math.Max(_wait, 1.4);
        var tw = CreateTween();
        tw.TweenProperty(Sprite, "position:y", -14.0, 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(Sprite, "position:y", 0.0, 0.18).SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
    }

    private void GoNear(double x, double y, double r, string goal, string text)
    {
        var p = _space.RandomPoint(_rng, goal == "swim" ? "water" : "land", x, y, r);
        if (p == null) return;
        GoTo(p.Value.x, p.Value.y, goal, text);
    }

    private void GoTo(double x, double y, string goal, string text)
    {
        if (M.Dorme && goal != "sleep") M.Dorme = false;
        _tx = x; _ty = y; _goal = goal; _actT = 0; _wait = 0;
        StateText = text;
    }

    // ---------- Rotina ----------
    private void Decide()
    {
        if (M.Dorme) { GoSleep(); return; }
        if (M.Energia < 18) { M.Dorme = true; GoSleep(); return; }
        if (M.Fome < 45 && _scene.BowlFood > 0) { GoEat(); return; }
        double r = _rng.NextDouble();
        if (_moveMode == "both" && r < 0.25) { var w = _space.Zone("water"); if (w != null) { GoNear(w.X, w.Y, 60, "swim", "Indo nadar"); return; } }
        if (r < 0.40 && M.Energia > 35) { var z = _space.Zone("train"); if (z != null) { GoNear(z.X, z.Y, 30, "train", "Indo treinar"); return; } }
        if (r < 0.55 && M.Alegria < 70) { GoPlay(); return; }
        if (r < 0.65) { var z = _space.Zone("nap"); if (z != null) { GoNear(z.X, z.Y, 30, "rest", "Descansando na sombra"); return; } }
        var p = _space.RandomPoint(_rng, _moveMode, _lx, _ly, 120);
        if (p != null) GoTo(p.Value.x, p.Value.y, "", "Passeando");
    }

    private void Arrive()
    {
        string g = _goal;
        _goal = "";
        switch (g)
        {
            case "eat":
                if (_scene.TakeFood())
                {
                    M.Fome = Rules.Clamp01(M.Fome + 35); M.Alegria = Rules.Clamp01(M.Alegria + 4);
                    StateText = "Comendo"; Sprite.Play("happy", true); _actT = 2.2;
                    _scene.Crumbs(Position + new Vector2(16, -10));
                }
                else { StateText = "O potinho está vazio"; Sprite.Play("sad", true); _wait = 2; }
                break;
            case "sleep":
                M.Dorme = true; StateText = "Dormindo"; Sprite.Play("sleep", true); _actT = 0;
                break;
            case "play":
                M.Alegria = Rules.Clamp01(M.Alegria + 18); M.Energia = Rules.Clamp01(M.Energia - 8); M.Fome = Rules.Clamp01(M.Fome - 4);
                StateText = "Brincando"; _actT = 3.0; Hop(4);
                break;
            case "train":
                M.Energia = Rules.Clamp01(M.Energia - 6); M.Alegria = Rules.Clamp01(M.Alegria + 3);
                StateText = "Treinando"; _actT = 2.6; Shake();
                break;
            case "swim":
                M.Alegria = Rules.Clamp01(M.Alegria + 6);
                StateText = "Nadando"; _actT = 3.0; Sprite.Play("happy", true);
                break;
            case "rest":
                M.Energia = Rules.Clamp01(M.Energia + 4);
                StateText = "Descansando"; _actT = 3.0; Sprite.Play("blink", true);
                break;
            default:
                StateText = "Passeando"; _wait = 1 + _rng.NextDouble() * 3;
                Sprite.Play(Rules.Mood(M));
                break;
        }
        _scene.SaveSoon();
    }

    private void Hop(int n)
    {
        var tw = CreateTween();
        for (int i = 0; i < n; i++)
        {
            tw.TweenProperty(Sprite, "position:y", -18.0, 0.16).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(Sprite, "position:y", 0.0, 0.16).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        }
        Sprite.Play("happy", true);
    }

    private void Shake()
    {
        var tw = CreateTween();
        for (int i = 0; i < 6; i++)
        {
            tw.TweenProperty(Sprite, "position:x", i % 2 == 0 ? 6.0 : -6.0, 0.07);
        }
        tw.TweenProperty(Sprite, "position:x", 0.0, 0.07);
    }

    public override void _Process(double delta)
    {
        if (M == null) return;

        // seguindo para um alvo
        if (_tx.HasValue)
        {
            double dx = _tx.Value - _lx, dy = _ty.Value - _ly, dist = Math.Sqrt(dx * dx + dy * dy);
            double speed = (_goal == "sleep" || M.Energia < 25 ? 26 : 40) * delta;
            if (dist <= Math.Max(2, speed))
            {
                _lx = _tx.Value; _ly = _ty.Value; _tx = null; _ty = null;
                Sync();
                Arrive();
                return;
            }
            var (nx, ny) = _space.Step(_lx, _ly, _lx + dx / dist * speed, _ly + dy / dist * speed, _goal == "swim" ? "both" : _moveMode);
            if (Math.Abs(nx - _lx) < 0.001 && Math.Abs(ny - _ly) < 0.001)
            {
                // preso: desiste e escolhe outra coisa
                _tx = null; _ty = null; _goal = ""; _wait = 0.6;
                return;
            }
            Sprite.Face((float)(nx - _lx));
            _lx = nx; _ly = ny;
            Sync();
            Sprite.Play("walk");
            bool inWater = _space.InWater(_lx, _ly);
            Sprite.Modulate = inWater ? new Color(0.8f, 0.9f, 1.1f) : Colors.White;
            return;
        }

        if (M.Dorme)
        {
            if (Sprite.Mode != "sleep") Sprite.Play("sleep", true);
            StateText = "Dormindo";
            _zzz -= delta;
            if (_zzz <= 0) { _zzz = 1.6; Ui.Float(this, new Vector2(18, -60), "z", new Color(0.8f, 0.85f, 1f), 22, 40, 1.4f); }
            return;
        }

        if (_actT > 0) { _actT -= delta; if (_actT <= 0) { Sprite.Play(Rules.Mood(M)); _wait = 0.8 + _rng.NextDouble() * 2; } return; }
        if (Sprite.Mode == "walk") Sprite.Play(Rules.Mood(M));
        _wait -= delta;
        if (_wait <= 0) Decide();
    }
}
