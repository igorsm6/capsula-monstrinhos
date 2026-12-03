using System;
using Godot;

namespace Capsula;

/// Troca de tela com a animação do vórtice (a mesma da versão web: 12 quadros de 305×419).
public partial class Router : CanvasLayer
{
    public static Router I { get; private set; }
    public bool Busy { get; private set; }

    private ColorRect _dim;
    private TextureRect _vortex;
    private AtlasTexture _frame;
    private const int Frames = 12, FrameW = 305, FrameH = 419;
    private const double FrameTime = 0.08;

    public override void _EnterTree()
    {
        I = this;
        Layer = 100;
        _dim = new ColorRect { Color = new Color("061620"), MouseFilter = Control.MouseFilterEnum.Stop, Visible = false };
        _dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_dim);
        _frame = new AtlasTexture { Atlas = GD.Load<Texture2D>("res://assets/fx/vortex.webp"), Region = new Rect2(0, 0, FrameW, FrameH) };
        _vortex = new TextureRect
        {
            Texture = _frame,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _vortex.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _dim.AddChild(_vortex);
    }

    /// Mostra o vórtice, troca a cena no quadro 9 e some.
    public async void Go(string scenePath, Action beforeSwap = null)
    {
        if (Busy) return;
        Busy = true;
        Game.I.Save();
        _dim.Visible = true;
        _dim.Modulate = new Color(1, 1, 1, 0);
        var fadeIn = CreateTween();
        fadeIn.TweenProperty(_dim, "modulate:a", 1.0, 0.15);
        bool swapped = false;
        for (int k = 0; k < Frames; k++)
        {
            _frame.Region = new Rect2(k * FrameW, 0, FrameW, FrameH);
            if (k == 9 && !swapped)
            {
                swapped = true;
                beforeSwap?.Invoke();
                GetTree().ChangeSceneToFile(scenePath);
            }
            await ToSignal(GetTree().CreateTimer(FrameTime), SceneTreeTimer.SignalName.Timeout);
        }
        var fadeOut = CreateTween();
        fadeOut.TweenProperty(_dim, "modulate:a", 0.0, 0.18);
        await ToSignal(fadeOut, Tween.SignalName.Finished);
        _dim.Visible = false;
        Busy = false;
    }
}
