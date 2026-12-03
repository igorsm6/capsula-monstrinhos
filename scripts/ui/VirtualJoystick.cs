using Godot;

namespace Capsula;

/// Joystick de toque: aparece onde o dedo encosta na metade esquerda da área de controle.
/// No PC, o mouse também funciona (clique e arraste).
public partial class VirtualJoystick : Control
{
    public Vector2 Value { get; private set; }
    private const float Radius = 90;
    private int _finger = -1;
    private bool _mouse;
    private Vector2 _center;
    private Vector2 _knob;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        _center = Size / 2;
        _knob = _center;
    }

    public override void _GuiInput(InputEvent e)
    {
        switch (e)
        {
            case InputEventScreenTouch t when t.Pressed && _finger < 0:
                _finger = t.Index; Begin(t.Position); AcceptEvent(); break;
            case InputEventScreenTouch t when !t.Pressed && t.Index == _finger:
                _finger = -1; End(); AcceptEvent(); break;
            case InputEventScreenDrag d when d.Index == _finger:
                MoveTo(d.Position); AcceptEvent(); break;
            case InputEventMouseButton mb when mb.ButtonIndex == MouseButton.Left && _finger < 0:
                if (mb.Pressed) { _mouse = true; Begin(mb.Position); } else if (_mouse) { _mouse = false; End(); }
                AcceptEvent(); break;
            case InputEventMouseMotion mm when _mouse:
                MoveTo(mm.Position); AcceptEvent(); break;
        }
    }

    private void Begin(Vector2 p) { _center = p; _knob = p; Value = Vector2.Zero; QueueRedraw(); }
    private void End() { _center = Size / 2; _knob = _center; Value = Vector2.Zero; QueueRedraw(); }

    private void MoveTo(Vector2 p)
    {
        var d = p - _center;
        if (d.Length() > Radius) d = d.Normalized() * Radius;
        _knob = _center + d;
        Value = d.Length() < 12 ? Vector2.Zero : d / Radius;
        QueueRedraw();
    }

    public override void _Draw()
    {
        bool active = _finger >= 0 || _mouse;
        DrawCircle(_center, Radius, new Color(0, 0, 0, active ? 0.35f : 0.2f));
        DrawArc(_center, Radius, 0, Mathf.Tau, 48, new Color(1, 1, 1, 0.25f), 3);
        DrawCircle(_knob, 40, new Color(0.85f, 0.64f, 0.25f, active ? 0.85f : 0.45f));
        DrawArc(_knob, 40, 0, Mathf.Tau, 32, new Color(1, 0.95f, 0.8f, 0.6f), 2);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized && _finger < 0 && !_mouse) { _center = Size / 2; _knob = _center; QueueRedraw(); }
    }
}
