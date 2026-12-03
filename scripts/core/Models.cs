// Lógica pura (sem Godot): pode ser compilada e testada fora do editor.
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Capsula.Core;

public sealed class SpeciesProfile
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("mods")] public Dictionary<string, double> Mods { get; set; } = new();
    public double Mod(string k) => Mods.TryGetValue(k, out var v) ? v : 0;
}

public sealed class AttackInfo
{
    [JsonPropertyName("n")] public string Name { get; set; } = "";
    [JsonPropertyName("d")] public string Desc { get; set; } = "";
}

public sealed class SpeciesDef
{
    [JsonIgnore] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("profile")] public SpeciesProfile Profile { get; set; } = new();
    [JsonPropertyName("basic")] public AttackInfo Basic { get; set; } = new();
    [JsonPropertyName("cls")] public string Cls { get; set; }
    [JsonPropertyName("boss")] public bool Boss { get; set; }
}

public sealed class ExitDef
{
    [JsonPropertyName("r")] public int[] R { get; set; } = new int[4];
    [JsonPropertyName("to")] public string To { get; set; }
    [JsonPropertyName("at")] public int[] At { get; set; }
    [JsonPropertyName("portal")] public int Portal { get; set; }
    [JsonPropertyName("msg")] public string Msg { get; set; }
    public bool Contains(double x, double y) => x >= R[0] && x <= R[2] && y >= R[1] && y <= R[3];
    public double CenterX => (R[0] + R[2]) / 2.0;
    public double CenterY => (R[1] + R[3]) / 2.0;
}

public sealed class OccluderDef
{
    [JsonPropertyName("b")] public int[] B { get; set; } = new int[4];
    [JsonPropertyName("base")] public int Base { get; set; }
}

public sealed class NpcDef
{
    public string Sprite = "";
    public double X, Y;
    public string Name = "";
    public string Line = "";
}

public sealed class AreaDef
{
    [JsonIgnore] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("hint")] public string Hint { get; set; } = "";
    [JsonPropertyName("exits")] public List<ExitDef> Exits { get; set; } = new();
    [JsonPropertyName("doors")] public List<JsonElement> DoorsRaw { get; set; } = new();
    [JsonPropertyName("fires")] public List<int[]> Fires { get; set; } = new();
    [JsonPropertyName("bushes")] public List<int[]> Bushes { get; set; } = new();
    [JsonPropertyName("lights")] public List<JsonElement> LightsRaw { get; set; } = new();
    [JsonPropertyName("npcs")] public List<JsonElement> NpcsRaw { get; set; } = new();
    [JsonPropertyName("occ")] public List<OccluderDef> Occ { get; set; } = new();
    [JsonPropertyName("spawn")] public int[] Spawn { get; set; }
    [JsonPropertyName("safe")] public bool Safe { get; set; }
    [JsonPropertyName("pool")] public string Pool { get; set; }
    [JsonPropertyName("lv")] public int[] Lv { get; set; }
    [JsonPropertyName("mask")] public string Mask { get; set; } = "";
    [JsonPropertyName("N")] public int N { get; set; }

    public IEnumerable<NpcDef> Npcs()
    {
        foreach (var e in NpcsRaw)
        {
            if (e.ValueKind != JsonValueKind.Array || e.GetArrayLength() < 5) continue;
            yield return new NpcDef
            {
                Sprite = e[0].GetString() ?? "",
                X = e[1].GetDouble(),
                Y = e[2].GetDouble(),
                Name = e[3].GetString() ?? "",
                Line = (e[4].GetString() ?? "").Trim('"'),
            };
        }
    }

    /// Portas: [x, y, tipo] com tipo "home" (volta à cápsula) ou "heal" (abrigo).
    public IEnumerable<(double x, double y, string kind)> Doors()
    {
        foreach (var e in DoorsRaw)
            if (e.ValueKind == JsonValueKind.Array && e.GetArrayLength() >= 3)
                yield return (e[0].GetDouble(), e[1].GetDouble(), e[2].GetString() ?? "");
    }

    /// Luzes: [x, y, raio, tipo].
    public IEnumerable<(double x, double y, double r, string kind)> Lights()
    {
        foreach (var e in LightsRaw)
            if (e.ValueKind == JsonValueKind.Array && e.GetArrayLength() >= 4)
                yield return (e[0].GetDouble(), e[1].GetDouble(), e[2].GetDouble(), e[3].GetString() ?? "");
    }
}

public sealed class SpriteSheetDef
{
    [JsonPropertyName("w")] public int W { get; set; }
    [JsonPropertyName("h")] public int H { get; set; }
    [JsonPropertyName("cols")] public int Cols { get; set; }
    [JsonPropertyName("rows")] public List<string> Rows { get; set; } = new();
    [JsonPropertyName("counts")] public Dictionary<string, int> Counts { get; set; } = new();
    public int Row(string mode) { int i = Rows.IndexOf(mode); return i < 0 ? 0 : i; }
    public int Count(string mode) => Counts.TryGetValue(mode, out var c) && c > 0 ? c : 1;
}

public sealed class RulesDef
{
    [JsonPropertyName("G_POOL")] public List<string> GPool { get; set; } = new();
    [JsonPropertyName("H_POOL")] public List<string> HPool { get; set; } = new();
    [JsonPropertyName("ADV")] public Dictionary<string, List<string>> Adv { get; set; } = new();
    [JsonPropertyName("FXC")] public Dictionary<string, List<string>> Fxc { get; set; } = new();
}

public sealed class HabitatZone
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("x")] public double X { get; set; }
    [JsonPropertyName("y")] public double Y { get; set; }
}

public sealed class HabitatMap
{
    [JsonPropertyName("W")] public double W { get; set; }
    [JsonPropertyName("H")] public double H { get; set; }
    [JsonPropertyName("walk")] public List<double[]> Walk { get; set; } = new();
    [JsonPropertyName("water")] public List<double[]> Water { get; set; } = new();
    [JsonPropertyName("occ")] public Dictionary<string, int[]> Occ { get; set; } = new();
}

public sealed class HabitatDef
{
    [JsonPropertyName("map")] public HabitatMap Map { get; set; } = new();
    [JsonPropertyName("obst")] public List<double[]> Obst { get; set; } = new();
    [JsonPropertyName("zones")] public List<HabitatZone> Zones { get; set; } = new();
}

public sealed class AtlasDef
{
    [JsonPropertyName("sprites")] public Dictionary<string, int[]> Sprites { get; set; } = new();
    [JsonPropertyName("anch")] public Dictionary<string, int[]> Anch { get; set; } = new();
}

public static class JsonIo
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };
    public static T Parse<T>(string text) => JsonSerializer.Deserialize<T>(text, Options) ?? throw new InvalidOperationException("JSON vazio");
    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);
}
