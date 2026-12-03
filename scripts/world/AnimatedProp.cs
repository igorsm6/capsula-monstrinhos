using Godot;

namespace Capsula;

/// Sprite de quadros em tira (fogueira) ou do atlas (NPCs andando no lugar), com âncora nos pés.
public partial class AnimatedProp : Node2D
{
    private Sprite2D _s;
    private int _frames = 1;
    private double _fps = 8, _t;
    private int _f;
    private string _atlasKey;

    /// Tira horizontal: frames de largura fw.
    public static AnimatedProp Strip(Texture2D tex, int frames, double fps, float scale)
    {
        var p = new AnimatedProp { _frames = frames, _fps = fps };
        p._s = new Sprite2D { Texture = tex, Hframes = frames, Centered = true, Scale = new Vector2(scale, scale), TextureFilter = TextureFilterEnum.Linear };
        p._s.Offset = new Vector2(0, -tex.GetHeight() / 2f);
        p.AddChild(p._s);
        return p;
    }

    /// Personagem do atlas: chaves "nome0", "nome1"… com âncora em ANCH.
    public static AnimatedProp Atlas(string key, int frames, double fps, float scale)
    {
        var p = new AnimatedProp { _frames = frames, _fps = fps, _atlasKey = key };
        p._s = new Sprite2D { Centered = false, Scale = new Vector2(scale, scale), TextureFilter = TextureFilterEnum.Nearest };
        p.AddChild(p._s);
        p.ApplyAtlas();
        return p;
    }

    public bool Flip { set { if (_s != null) { _s.FlipH = value; ApplyAtlas(); } } }

    private void ApplyAtlas()
    {
        if (_atlasKey == null) return;
        var tex = Data.I.AtlasFrame(_atlasKey + _f % _frames) ?? Data.I.AtlasFrame(_atlasKey + "0");
        if (tex == null) return;
        _s.Texture = tex;
        var anch = Data.I.Atlas.Anch.TryGetValue(_atlasKey, out var a) ? a : new[] { (int)(tex.GetWidth() / 2), (int)tex.GetHeight() };
        float ax = _s.FlipH ? tex.GetWidth() - anch[0] : anch[0];
        _s.Position = new Vector2(-ax, -tex.GetHeight()) * _s.Scale;
    }

    public override void _Process(double delta)
    {
        if (_frames <= 1) return;
        _t += delta;
        if (_t < 1 / _fps) return;
        _t = 0;
        _f = (_f + 1) % _frames;
        if (_atlasKey != null) ApplyAtlas(); else _s.Frame = _f;
    }
}
