using System;
using Capsula.Core;
using Godot;

namespace Capsula;

/// O parceiro controlado pelo jogador na exploração.
public partial class Player : Node2D
{
    public MonsterData M { get; private set; }
    public SpeciesDef Def { get; private set; }
    public MonsterSprite Sprite { get; private set; }
    public double Mp;
    public Vector2 Facing = Vector2.Right;
    public bool Invulnerable => _inv > 0 || _dash > 0;

    private WorldScene _world;
    private AreaGrid _grid;
    private double _inv, _dash, _dashCd, _atkCd, _regenDelay;
    private Vector2 _dashDir;

    public const double DodgeCost = 5, DodgeTime = 0.18, DodgeInv = 0.33, DodgeCd = 0.6;
    public const double AttackCd = 0.38;

    public void Setup(WorldScene world, AreaGrid grid, MonsterData m)
    {
        _world = world; _grid = grid; M = m;
        Def = Data.I.Sp(m.Sp);
        Sprite = MonsterSprite.Make(m.Sp);
        AddChild(Sprite);
        Mp = Rules.MaxMp(m);
    }

    public double MaxMp => Rules.MaxMp(M);
    public double MaxHp => Game.I.MaxHp(M);
    public bool Dead => M.Hp <= 0;

    public void Move(Vector2 input, double delta)
    {
        if (Dead) return;
        _inv = Math.Max(0, _inv - delta);
        _dashCd = Math.Max(0, _dashCd - delta);
        _atkCd = Math.Max(0, _atkCd - delta);
        _regenDelay = Math.Max(0, _regenDelay - delta);
        if (_regenDelay <= 0) Mp = Math.Min(MaxMp, Mp + 2 * delta);

        Vector2 step;
        if (_dash > 0)
        {
            _dash -= delta;
            step = _dashDir * (float)(520 * delta);
        }
        else
        {
            if (input.Length() > 1) input = input.Normalized();
            step = input * (float)(Rules.MoveSpeed(Def) * delta);
            if (input.Length() > 0.1f) Facing = input.Normalized();
        }
        if (step.LengthSquared() > 0.0001f)
        {
            var (nx, ny) = _grid.Move(Position.X, Position.Y, step.X, step.Y);
            Sprite.Face((float)(nx - Position.X) + (_dash > 0 ? 0 : input.X));
            Position = new Vector2((float)nx, (float)ny);
            Sprite.Play("walk");
        }
        else Sprite.Play(Dead ? "sad" : "ok");

        // piscar enquanto invulnerável
        Sprite.Modulate = _inv > 0 && ((int)(_inv * 20) % 2 == 0) ? new Color(1, 1, 1, 0.45f) : Colors.White;
    }

    public bool TryDodge(Vector2 input)
    {
        if (Dead || _dashCd > 0 || _dash > 0) return false;
        if (Mp < DodgeCost) { _world.Float(Position + new Vector2(0, -80), "sem energia", Ui.Blue); return false; }
        Mp -= DodgeCost; _regenDelay = 2.5;
        _dashDir = input.Length() > 0.1f ? input.Normalized() : Facing;
        _dash = DodgeTime; _inv = DodgeInv; _dashCd = DodgeCd;
        _world.Puff(Position, new Color(1, 1, 1, 0.6f), 8);
        return true;
    }

    public bool CanAttack => !Dead && _atkCd <= 0 && _dash <= 0;

    /// Ataque básico: projétil (água, fogo, gelo, luz, sombra) ou golpe em arco (planta, pedra).
    public void Attack(Vector2 aim)
    {
        if (!CanAttack) return;
        _atkCd = AttackCd;
        if (aim.LengthSquared() < 0.01f) aim = Facing;
        aim = aim.Normalized();
        Facing = aim;
        Sprite.Face(aim.X);
        double dmg = Rules.BaseDamage(M, Def);
        bool crit = GD.Randf() < Rules.CritChance(Def);
        if (crit) dmg *= 1.6;
        string t = Def?.Type ?? "";
        if (t == "planta" || t == "pedra")
            _world.MeleeArc(this, aim, dmg * 1.3, crit, t);
        else
            _world.SpawnProjectile(Position + new Vector2(0, -28) + aim * 20, aim, 420, dmg, crit, t, fromPlayer: true);
        var tw = CreateTween();
        tw.TweenProperty(Sprite, "position", new Vector2(aim.X * 8, aim.Y * 5), 0.06);
        tw.TweenProperty(Sprite, "position", Vector2.Zero, 0.1);
    }

    public void Hurt(double amount, Vector2 from)
    {
        if (Dead || Invulnerable) return;
        M.Hp = Math.Max(0, M.Hp - amount);
        _inv = 0.65;
        _world.Float(Position + new Vector2(0, -70), "-" + Math.Round(amount), Ui.Red, 28);
        _world.Shake(6);
        var push = (Position - from).Normalized() * 14;
        var (nx, ny) = _grid.Move(Position.X, Position.Y, push.X, push.Y);
        Position = new Vector2((float)nx, (float)ny);
        Sprite.Play("sad", true);
        if (M.Hp <= 0) _world.PlayerFainted();
    }

    public void Heal(double amount)
    {
        if (amount <= 0) return;
        double before = M.Hp;
        M.Hp = Math.Min(MaxHp, M.Hp + amount);
        if (M.Hp > before) _world.Float(Position + new Vector2(0, -80), "+" + Math.Round(M.Hp - before), Ui.Mint, 26);
    }
}
