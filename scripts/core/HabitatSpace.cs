using System;
using System.Collections.Generic;

namespace Capsula.Core;

/// Espaço do habitat em coordenadas lógicas (470 × 836). A imagem de fundo é 2× maior.
public sealed class HabitatSpace
{
    public const double Scale = 941.0 / 470.0;
    private readonly HabitatDef _def;
    public HabitatSpace(HabitatDef def) { _def = def; }
    public HabitatDef Def => _def;

    public static bool Contains(List<double[]> poly, double x, double y)
    {
        bool inside = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            double a = poly[i][0], b = poly[i][1], c = poly[j][0], d = poly[j][1];
            if ((b > y) != (d > y) && x < (c - a) * (y - b) / (d - b) + a) inside = !inside;
        }
        return inside;
    }

    public bool InWater(double x, double y) => Contains(_def.Map.Water, x, y);

    /// mode: "land" (chão seco), "water" (só água), "both".
    public bool Stand(double x, double y, string mode = "land", double r = 4)
    {
        foreach (var (dx, dy) in new[] { (0.0, 0.0), (-r, 0.0), (r, 0.0), (0.0, -r), (0.0, r) })
        {
            double a = x + dx, b = y + dy;
            bool w = Contains(_def.Map.Water, a, b), land = Contains(_def.Map.Walk, a, b);
            bool ok = mode == "water" ? w : mode == "both" ? (w || land) : (land && !w);
            if (!ok) return false;
            foreach (var o in _def.Obst)
                if ((a - o[0]) * (a - o[0]) + ((b - o[1]) * 1.6) * ((b - o[1]) * 1.6) < o[2] * o[2]) return false;
        }
        return true;
    }

    public HabitatZone Zone(string id) => _def.Zones.Find(z => z.Id == id);

    /// Sorteia um ponto válido; tenta perto de (cx, cy) dentro do raio dado.
    public (double x, double y)? RandomPoint(Random rng, string mode = "land", double cx = -1, double cy = -1, double radius = 0)
    {
        for (int i = 0; i < 80; i++)
        {
            double x, y;
            if (radius > 0) { double a = rng.NextDouble() * Math.PI * 2, d = rng.NextDouble() * radius; x = cx + Math.Cos(a) * d; y = cy + Math.Sin(a) * d; }
            else { x = rng.NextDouble() * _def.Map.W; y = rng.NextDouble() * _def.Map.H; }
            if (Stand(x, y, mode)) return (x, y);
        }
        return null;
    }

    /// Passo com deslizamento.
    public (double x, double y) Step(double x, double y, double nx, double ny, string mode = "land")
    {
        if (Stand(nx, ny, mode)) return (nx, ny);
        if (Stand(nx, y, mode)) return (nx, y);
        if (Stand(x, ny, mode)) return (x, ny);
        return (x, y);
    }
}
