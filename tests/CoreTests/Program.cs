using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Capsula.Core;

static class P
{
    static int pass, fail;
    static void Ok(bool c, string name) { if (c) pass++; else { fail++; Console.WriteLine("FALHOU: " + name); } }

    static int Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : "../..";
        var species = JsonIo.Parse<Dictionary<string, SpeciesDef>>(File.ReadAllText(Path.Combine(root, "data/species.json")));
        var areas = JsonIo.Parse<Dictionary<string, AreaDef>>(File.ReadAllText(Path.Combine(root, "data/areas.json")));
        var rules = JsonIo.Parse<RulesDef>(File.ReadAllText(Path.Combine(root, "data/rules.json")));
        var hab = JsonIo.Parse<HabitatDef>(File.ReadAllText(Path.Combine(root, "data/habitat.json")));
        var sprites = JsonIo.Parse<Dictionary<string, SpriteSheetDef>>(File.ReadAllText(Path.Combine(root, "data/sprites.json")));
        var atlas = JsonIo.Parse<AtlasDef>(File.ReadAllText(Path.Combine(root, "data/atlas.json")));

        // Dados
        Ok(species.Count >= 16, "16+ espécies");
        Ok(species["gota"].Name == "Aquolotl" && species["gota"].Type == "água", "Aquolotl é água");
        Ok(species["gota"].Profile.Mods.Count > 0, "perfil com bônus");
        Ok(areas.Count == 10, "10 áreas");
        foreach (var (k, a) in areas)
        {
            Ok(a.N == 156 && a.Mask.Length == a.N * a.N, "máscara " + k);
            var g = new AreaGrid(a.Mask, a.N);
            if (a.Spawn != null) Ok(g.NearestFree(a.Spawn[0], a.Spawn[1]) is var p && g.CanStand(p.x, p.y), "spawn livre " + k);
            foreach (var e in a.Exits.Where(e => e.To != null))
            {
                Ok(areas.ContainsKey(e.To), $"saída {k}->{e.To} existe");
                if (e.At != null && areas.TryGetValue(e.To, out var dst))
                {
                    var dg = new AreaGrid(dst.Mask, dst.N);
                    var q = dg.NearestFree(e.At[0], e.At[1]);
                    Ok(dg.CanStand(q.x, q.y), $"chegada {k}->{e.To} livre");
                }
            }
        }
        Ok(areas["vila"].Npcs().Count() >= 3, "NPCs da vila");
        Ok(areas["vila"].Npcs().All(n => atlas.Anch.ContainsKey(n.Sprite) || n.Sprite.Length > 0), "NPC com sprite");
        Ok(areas["vila"].Doors().Any(d => d.kind == "home"), "porta de casa na vila");
        Ok(areas["rota"].Bushes.Count == 4, "4 arbustos na rota");
        Ok(sprites.Keys.All(species.ContainsKey), "sprites de espécies conhecidas");
        Ok(sprites["gota"].Count("walk") == 8, "8 quadros de caminhada");
        Ok(rules.GPool.Count > 0 && rules.Adv.Count > 0, "regras");

        // Grade
        var vila = new AreaGrid(areas["vila"].Mask, 156);
        Ok(vila.Solid(-5, 10) && vila.CellAt(-1, -1) == 'X', "fora do mapa é sólido");
        var free = vila.NearestFree(612, 1150);
        var moved = vila.Move(free.x, free.y, 0, -400);
        Ok(vila.CanStand(moved.x, moved.y), "movimento termina em ponto válido");
        int wallHits = 0; var rnd = new Random(3);
        for (int i = 0; i < 2000; i++)
        {
            var mv = vila.Move(free.x, free.y, rnd.NextDouble() * 60 - 30, rnd.NextDouble() * 60 - 30);
            if (!vila.CanStand(mv.x, mv.y)) wallHits++; else free = mv;
        }
        Ok(wallHits == 0, "andar aleatório nunca entra na parede");
        var rota = new AreaGrid(areas["rota"].Mask, 156);
        int grass = 0; for (int y = 0; y < 1254; y += 8) for (int x = 0; x < 1254; x += 8) if (rota.IsGrass(x, y)) grass++;
        Ok(grass > 2000, "rota tem mato alto");

        // Regras
        var m = new MonsterData { Sp = "gota", Lv = 1 };
        var gota = species["gota"];
        Ok(Rules.MaxHp(m, gota) > 20, "vida máxima");
        Ok(Rules.XpToNext(3) == 60 && Rules.XpToNext(15) == 300, "XP igual à versão web");
        m.Hp = 1; int ups = Rules.GainXp(m, 20 + 40 + 5, gota);
        Ok(ups == 2 && m.Lv == 3 && m.Xp == 5 && m.Hp == Rules.MaxHp(m, gota), "subir 2 níveis e curar");
        Ok(Rules.ElementMult("água", "fogo", rules.Adv) == 1.5, "água vence fogo");
        Ok(Rules.ElementMult("fogo", "água", rules.Adv) == 0.7, "fogo perde para água");
        Ok(Rules.CaptureChance(1, 100, 0, false) > Rules.CaptureChance(100, 100, 0, false), "captura melhor com selvagem fraco");
        Ok(Rules.CaptureChance(0, 100, 0, true) <= 0.95 && Rules.CaptureChance(100, 100, 2, false) >= 0.05, "captura entre 5% e 95%");
        var d = new MonsterData { Fome = 50, Alegria = 50, Energia = 50 };
        Rules.Decay(d, 10); Ok(d.Fome < 50 && d.Energia < 50, "necessidades caem");
        d.Dorme = true; double e0 = d.Energia; Rules.Decay(d, 10); Ok(d.Energia > e0, "dormir recupera energia");
        Rules.Decay(d, 1000); Ok(d.Fome == 0 && !d.Dorme && d.Energia == 100, "limites 0-100 e acorda");

        // Save
        var s = SaveData.NewGame("gota", "Aquolotl", 100);
        Ok(s.Mons.Count == 1 && s.Partner == s.Sel && s.Item("cap") == 5, "novo jogo");
        var json = JsonIo.Write(s);
        var s2 = JsonIo.Parse<SaveData>(json);
        Ok(s2.Mons[0].Sp == "gota" && s2.Item("berry") == 5, "salvar e carregar");
        s2.Mons.Add(new MonsterData { Id = "m1", Sp = "inexistente" });
        s2.Mons.Add(new MonsterData { Id = "m1", Sp = "brasa", Lv = 999, Hp = double.NaN, Fome = -5 });
        s2.Inv["cap"] = -3; s2.Sel = "zzz";
        s2.Normalize(species.ContainsKey, mm => Rules.MaxHp(mm, species[mm.Sp]));
        Ok(s2.Mons.Count == 2 && s2.Mons.Select(x => x.Id).Distinct().Count() == 2, "remove espécie inválida e IDs repetidos");
        Ok(s2.Mons[1].Lv == Rules.MaxLevel && s2.Mons[1].Fome == 0 && double.IsFinite(s2.Mons[1].Hp), "corrige valores");
        Ok(s2.Item("cap") == 0 && s2.Sel == s2.Mons[0].Id, "corrige inventário e seleção");

        // Habitat
        var hs = new HabitatSpace(hab);
        Ok(hab.Zones.Count == 6, "6 zonas do habitat");
        foreach (var z in hab.Zones) Ok(hs.RandomPoint(new Random(1), z.Id == "water" ? "water" : "land", z.X, z.Y, 60) != null, "ponto perto da zona " + z.Id);
        var pt = hs.RandomPoint(new Random(2)); Ok(pt != null && hs.Stand(pt.Value.x, pt.Value.y), "ponto aleatório válido");

        Console.WriteLine($"{pass} passaram, {fail} falharam");
        return fail == 0 ? 0 : 1;
    }
}
