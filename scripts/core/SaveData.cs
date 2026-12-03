using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Capsula.Core;

public sealed class MonsterData
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("sp")] public string Sp { get; set; } = "";
    [JsonPropertyName("nick")] public string Nick { get; set; } = "";
    [JsonPropertyName("lv")] public int Lv { get; set; } = 1;
    [JsonPropertyName("xp")] public int Xp { get; set; }
    [JsonPropertyName("hp")] public double Hp { get; set; } = 1;
    [JsonPropertyName("fome")] public double Fome { get; set; } = 80;
    [JsonPropertyName("alegria")] public double Alegria { get; set; } = 80;
    [JsonPropertyName("energia")] public double Energia { get; set; } = 90;
    [JsonPropertyName("dorme")] public bool Dorme { get; set; }
    [JsonPropertyName("personality")] public string Personality { get; set; } = "Tranquilo";
}

public sealed class SaveData
{
    public const int CurrentVersion = 1;
    public const int MaxTeam = 10;

    [JsonPropertyName("version")] public int Version { get; set; } = CurrentVersion;
    [JsonPropertyName("mons")] public List<MonsterData> Mons { get; set; } = new();
    [JsonPropertyName("sel")] public string Sel { get; set; } = "";
    [JsonPropertyName("partner")] public string Partner { get; set; } = "";
    [JsonPropertyName("inv")] public Dictionary<string, int> Inv { get; set; } = new();
    [JsonPropertyName("area")] public string Area { get; set; } = "vila";
    [JsonPropertyName("seen")] public List<string> Seen { get; set; } = new();
    [JsonPropertyName("caught")] public List<string> Caught { get; set; } = new();
    [JsonPropertyName("lastTick")] public long LastTick { get; set; }
    [JsonPropertyName("nextId")] public int NextId { get; set; } = 1;

    public MonsterData Selected => Mons.FirstOrDefault(m => m.Id == Sel) ?? Mons.FirstOrDefault();
    public MonsterData PartnerMon => Mons.FirstOrDefault(m => m.Id == Partner) ?? Selected;

    public int Item(string k) => Inv.TryGetValue(k, out var v) ? v : 0;
    public void Add(string k, int n) { Inv[k] = Math.Max(0, Item(k) + n); }
    public bool Spend(string k, int n) { if (Item(k) < n) return false; Inv[k] = Item(k) - n; return true; }

    public MonsterData NewMonster(string sp, string nick, int lv, Random rng)
    {
        var m = new MonsterData
        {
            Id = "m" + NextId++,
            Sp = sp,
            Nick = nick,
            Lv = Math.Max(1, lv),
            Personality = Rules.Personalities[rng.Next(Rules.Personalities.Length)],
        };
        return m;
    }

    public static SaveData NewGame(string starterSp, string starterName, long now)
    {
        var s = new SaveData { LastTick = now };
        var m = s.NewMonster(starterSp, starterName, 1, new Random());
        s.Mons.Add(m);
        s.Sel = s.Partner = m.Id;
        s.Inv["berry"] = 5;
        s.Inv["cap"] = 5;
        s.Inv["gold"] = 0;
        s.Inv["pot"] = 3;
        s.Seen.Add(starterSp);
        s.Caught.Add(starterSp);
        return s;
    }

    /// Corrige valores inválidos vindos de saves antigos ou editados à mão.
    public void Normalize(Func<string, bool> speciesExists, Func<MonsterData, double> maxHp)
    {
        Mons = Mons.Where(m => m != null && speciesExists(m.Sp)).Take(MaxTeam).ToList();
        var ids = new HashSet<string>();
        foreach (var m in Mons)
        {
            if (string.IsNullOrWhiteSpace(m.Id) || !ids.Add(m.Id)) { m.Id = "m" + NextId++; ids.Add(m.Id); }
            m.Lv = Math.Clamp(m.Lv, 1, Rules.MaxLevel);
            m.Xp = Math.Max(0, m.Xp);
            m.Fome = Rules.Clamp01(m.Fome); m.Alegria = Rules.Clamp01(m.Alegria); m.Energia = Rules.Clamp01(m.Energia);
            double mx = maxHp(m);
            m.Hp = double.IsFinite(m.Hp) ? Math.Clamp(m.Hp, 0, mx) : mx;
        }
        if (Mons.Count > 0)
        {
            if (Mons.All(m => m.Id != Sel)) Sel = Mons[0].Id;
            if (Mons.All(m => m.Id != Partner)) Partner = Sel;
        }
        foreach (var k in Inv.Keys.ToList()) if (Inv[k] < 0) Inv[k] = 0;
        Version = CurrentVersion;
    }
}
