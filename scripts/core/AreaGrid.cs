using System;

namespace Capsula.Core;

/// Grade de colisão das áreas. Cada célula cobre 8 px da imagem (1254 px / 156 células).
/// '#' = bloqueado · '.' = livre · 'g' = livre com mato alto (onde nascem selvagens).
public sealed class AreaGrid
{
    public const double Cell = 8.0;
    public readonly int N;
    private readonly string _mask;

    public AreaGrid(string mask, int n)
    {
        if (n <= 0 || mask == null || mask.Length < n * n) throw new ArgumentException("Máscara inválida");
        _mask = mask; N = n;
    }

    public double Size => N * Cell;

    public char CellAt(double x, double y)
    {
        int cx = (int)Math.Floor(x / Cell), cy = (int)Math.Floor(y / Cell);
        if (cx < 0 || cy < 0 || cx >= N || cy >= N) return 'X';
        return _mask[cy * N + cx];
    }

    public bool Solid(double x, double y)
    {
        char c = CellAt(x, y);
        return c != '.' && c != 'g';
    }

    public bool IsGrass(double x, double y) => CellAt(x, y) == 'g';

    /// Os "pés" do monstrinho: quatro pontos ao redor da posição (mesma regra da versão web, ×2).
    public bool CanStand(double x, double y) =>
        !Solid(x - 10, y - 8) && !Solid(x + 10, y - 8) && !Solid(x - 10, y + 2) && !Solid(x + 10, y + 2);

    /// Move com deslizamento nas paredes, em passos pequenos para não atravessar quinas.
    public (double x, double y) Move(double x, double y, double dx, double dy)
    {
        double len = Math.Sqrt(dx * dx + dy * dy);
        int steps = Math.Max(1, (int)Math.Ceiling(len / 4.0));
        double sx = dx / steps, sy = dy / steps;
        for (int i = 0; i < steps; i++)
        {
            if (CanStand(x + sx, y + sy)) { x += sx; y += sy; continue; }
            if (sx != 0 && CanStand(x + sx, y)) { x += sx; continue; }
            if (sy != 0 && CanStand(x, y + sy)) { y += sy; continue; }
            break;
        }
        return (x, y);
    }

    /// Procura o ponto livre mais próximo (em espiral). Usado ao chegar numa área.
    public (double x, double y) NearestFree(double x, double y, Func<double, double, bool> extraOk = null)
    {
        bool Ok(double a, double b) => CanStand(a, b) && (extraOk == null || extraOk(a, b));
        if (Ok(x, y)) return (x, y);
        for (int r = 8; r < 400; r += 8)
            for (int k = 0; k < 24; k++)
            {
                double a = k / 24.0 * Math.PI * 2;
                double px = x + Math.Cos(a) * r, py = y + Math.Sin(a) * r;
                if (Ok(px, py)) return (px, py);
            }
        return (x, y);
    }
}
