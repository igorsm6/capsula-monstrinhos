using System.Collections.Generic;
using Capsula.Core;
using Godot;

namespace Capsula;

/// Carrega os dados do jogo (data/*.json) uma vez e guarda texturas em cache.
public partial class Data : Node
{
    public static Data I { get; private set; }

    public Dictionary<string, SpeciesDef> Species { get; private set; } = new();
    public Dictionary<string, AreaDef> Areas { get; private set; } = new();
    public Dictionary<string, SpriteSheetDef> Sheets { get; private set; } = new();
    public RulesDef Rules { get; private set; } = new();
    public HabitatDef Habitat { get; private set; } = new();
    public AtlasDef Atlas { get; private set; } = new();

    private readonly Dictionary<string, Texture2D> _tex = new();
    private readonly Dictionary<string, AreaGrid> _grids = new();

    public override void _EnterTree()
    {
        I = this;
        Species = Read<Dictionary<string, SpeciesDef>>("species");
        foreach (var (k, v) in Species) v.Id = k;
        Areas = Read<Dictionary<string, AreaDef>>("areas");
        foreach (var (k, v) in Areas) v.Id = k;
        Sheets = Read<Dictionary<string, SpriteSheetDef>>("sprites");
        Rules = Read<RulesDef>("rules");
        Habitat = Read<HabitatDef>("habitat");
        Atlas = Read<AtlasDef>("atlas");
    }

    private static T Read<T>(string name)
    {
        string path = $"res://data/{name}.json";
        string text = FileAccess.GetFileAsString(path);
        if (string.IsNullOrEmpty(text))
        {
            GD.PushError($"Não consegui ler {path}. Confira se a pasta data/ está no projeto e no filtro de exportação.");
            return default;
        }
        return JsonIo.Parse<T>(text);
    }

    public SpeciesDef Sp(string id) => id != null && Species.TryGetValue(id, out var s) ? s : null;

    public AreaGrid Grid(string area)
    {
        if (!_grids.TryGetValue(area, out var g))
        {
            var a = Areas[area];
            g = new AreaGrid(a.Mask, a.N);
            _grids[area] = g;
        }
        return g;
    }

    public Texture2D Tex(string path)
    {
        if (_tex.TryGetValue(path, out var t)) return t;
        t = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        _tex[path] = t;
        return t;
    }

    public Texture2D SpeciesSheet(string sp) => Tex($"res://assets/sprites/{sp}.png");
    public Texture2D ItemIcon(string item) => Tex($"res://assets/items/{item}.png") ?? Tex("res://assets/items/item.png");

    /// Recorte do atlas (NPCs, fogueira, arbustos…) como AtlasTexture.
    public AtlasTexture AtlasFrame(string key)
    {
        if (!Atlas.Sprites.TryGetValue(key, out var r)) return null;
        string ck = "atlas:" + key;
        if (_tex.TryGetValue(ck, out var cached)) return cached as AtlasTexture;
        var at = new AtlasTexture { Atlas = Tex("res://assets/fx/atlas.png"), Region = new Rect2(r[0], r[1], r[2], r[3]) };
        _tex[ck] = at;
        return at;
    }

    public Color TypeColor(string type, int i = 0)
    {
        if (type != null && Rules.Fxc.TryGetValue(type, out var list) && list.Count > 0)
            return Color.FromHtml(list[Mathf.Clamp(i, 0, list.Count - 1)]);
        return Colors.White;
    }
}
