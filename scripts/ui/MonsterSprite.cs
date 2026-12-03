using Capsula.Core;
using Godot;

namespace Capsula;

/// Sprite de monstrinho animado a partir da folha extraída (linhas: ok, happy, sad, sleep, blink, walk, mini).
/// Os desenhos originais olham para a direita.
public partial class MonsterSprite : Sprite2D
{
    public string Species { get; private set; }
    public string Mode { get; private set; } = "ok";
    public double Fps = 4;

    private SpriteSheetDef _sheet;
    private double _t;
    private int _frame;
    private double _blinkAt = 2;

    public static MonsterSprite Make(string sp)
    {
        var s = new MonsterSprite();
        s.SetSpecies(sp);
        return s;
    }

    public void SetSpecies(string sp)
    {
        Species = sp;
        _sheet = Data.I.Sheets.TryGetValue(sp, out var sh) ? sh : null;
        Texture = Data.I.SpeciesSheet(sp);
        TextureFilter = TextureFilterEnum.Nearest;
        Centered = true;
        if (_sheet != null)
        {
            Hframes = _sheet.Cols;
            Vframes = _sheet.Rows.Count;
            // âncora nos pés: o desenho fica acima do ponto (x, y)
            Offset = new Vector2(0, -_sheet.H / 2f + 4);
        }
        Play(Mode, true);
    }

    public void Play(string mode, bool restart = false)
    {
        if (_sheet == null) return;
        if (mode == Mode && !restart) return;
        Mode = mode;
        _frame = 0;
        _t = 0;
        Fps = mode == "walk" ? 10 : mode == "sleep" ? 1.5 : 3;
        Apply();
    }

    private void Apply()
    {
        if (_sheet == null) return;
        int n = _sheet.Count(Mode);
        Frame = _sheet.Row(Mode) * _sheet.Cols + (_frame % n);
    }

    public override void _Process(double delta)
    {
        if (_sheet == null) return;
        _t += delta;
        if (_t >= 1.0 / Fps)
        {
            _t = 0;
            _frame++;
            Apply();
        }
        // piscada ocasional quando parado
        if (Mode == "ok" || Mode == "happy")
        {
            _blinkAt -= delta;
            if (_blinkAt <= 0)
            {
                Frame = _sheet.Row("blink") * _sheet.Cols;
                if (_blinkAt < -0.14) _blinkAt = 2.5 + GD.Randf() * 3;
            }
        }
    }

    public void Face(float dirX)
    {
        if (dirX < -0.05f) FlipH = true;
        else if (dirX > 0.05f) FlipH = false;
    }
}
