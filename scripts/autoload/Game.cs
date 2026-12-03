using System;
using Capsula.Core;
using Godot;

namespace Capsula;

/// Estado do jogo, salvamento e passagem do tempo.
public partial class Game : Node
{
    public static Game I { get; private set; }
    public const string SavePath = "user://save.json";
    public const double MaxOfflineMinutes = 8 * 60;

    public SaveData S { get; private set; }
    public bool HasSave => S != null && S.Mons.Count > 0;

    /// Para onde a próxima cena de aventura deve levar o jogador.
    public string PendingArea = "vila";
    public Vector2? PendingAt;

    private double _tick;
    public readonly Random Rng = new();

    public override void _EnterTree()
    {
        I = this;
        Load();
    }

    public static long Now => (long)Time.GetUnixTimeFromSystem();

    public double MaxHp(MonsterData m) => Rules.MaxHp(m, Data.I.Sp(m.Sp));

    public void NewGame(string sp)
    {
        var def = Data.I.Sp(sp);
        S = SaveData.NewGame(sp, def?.Name ?? sp, Now);
        foreach (var m in S.Mons) m.Hp = MaxHp(m);
        Save();
    }

    public void Load()
    {
        S = null;
        if (!FileAccess.FileExists(SavePath)) return;
        try
        {
            var s = JsonIo.Parse<SaveData>(FileAccess.GetFileAsString(SavePath));
            s.Normalize(id => Data.I.Sp(id) != null, MaxHp);
            if (s.Mons.Count == 0) return;
            S = s;
            CatchUpOffline();
        }
        catch (Exception e)
        {
            GD.PushWarning("Save inválido, começando do zero: " + e.Message);
            S = null;
        }
    }

    public void Save()
    {
        if (S == null) return;
        S.LastTick = Now;
        using var f = FileAccess.Open(SavePath, FileAccess.ModeFlags.Write);
        if (f == null) { GD.PushError("Não consegui salvar: " + FileAccess.GetOpenError()); return; }
        f.StoreString(JsonIo.Write(S));
    }

    /// Tempo fora do jogo conta pela metade e no máximo 8 horas.
    private void CatchUpOffline()
    {
        if (S.LastTick <= 0) return;
        double minutes = Math.Min(MaxOfflineMinutes, Math.Max(0, (Now - S.LastTick) / 60.0)) * 0.5;
        foreach (var m in S.Mons) Rules.Decay(m, minutes);
    }

    public override void _Process(double delta)
    {
        if (S == null) return;
        _tick += delta;
        if (_tick < 10) return;
        foreach (var m in S.Mons) Rules.Decay(m, _tick / 60.0);
        _tick = 0;
        Save();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest || what == NotificationApplicationPaused) Save();
    }
}
