using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Capsula;

/// Teste automático do jogo rodando (só age quando o jogo é aberto com "-- --smoke=PASTA").
/// Percorre tela inicial → habitat → todas as áreas, faz combate e captura, e salva prints na PASTA.
/// Usado pelo GitHub Actions; no jogo normal não faz nada.
public partial class Smoke : Node
{
    private string _dir;
    private int _shot;
    private int _problems;

    public override void _Ready()
    {
        var arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--smoke="));
        if (arg == null) return;
        _dir = arg.Substring("--smoke=".Length);
        DirAccess.MakeDirRecursiveAbsolute(_dir);
        ProcessMode = ProcessModeEnum.Always;
        Run();
    }

    private async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);

    private async Task Shot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = GetViewport().GetTexture().GetImage();
        string path = $"{_dir}/{++_shot:00}_{name}.png";
        img.SavePng(path);
        GD.Print($"SMOKE print {path}");
    }

    private void Check(bool ok, string what)
    {
        if (ok) GD.Print("SMOKE ok   " + what);
        else { _problems++; GD.PrintErr("SMOKE FALHA " + what); }
    }

    private async Task Go(string scene)
    {
        GetTree().ChangeSceneToFile(scene);
        await Wait(0.3);
    }

    private async void Run()
    {
        try
        {
            await Wait(1.5);
            Check(GetTree().CurrentScene is TitleScreen, "tela inicial abriu");
            await Shot("titulo");

            Game.I.NewGame("gota");
            Check(Game.I.HasSave && Game.I.S.Mons.Count == 1, "novo jogo criado");
            await Go("res://scenes/Habitat.tscn");
            await Wait(3);
            Check(GetTree().CurrentScene is HabitatScene, "habitat abriu");
            await Shot("habitat");

            // equipe maior para ver a convivência
            foreach (var sp in new[] { "brasa", "folha", "pedra" })
            {
                var m = Game.I.S.NewMonster(sp, Data.I.Sp(sp)?.Name ?? sp, 3, Game.I.Rng);
                m.Hp = Game.I.MaxHp(m);
                Game.I.S.Mons.Add(m);
            }
            await Go("res://scenes/Habitat.tscn");
            await Wait(4);
            await Shot("habitat_equipe");

            foreach (var area in Data.I.Areas.Keys.OrderBy(k => k == "vila" ? 0 : k == "rota" ? 1 : 2))
            {
                Game.I.PendingArea = area;
                Game.I.PendingAt = null;
                await Go("res://scenes/World.tscn");
                await Wait(1.6);
                var w = GetTree().CurrentScene as WorldScene;
                Check(w != null && w.Area.Id == area, $"área {area} abriu");
                if (w == null) continue;
                var p = w.PlayerNode.Position;
                Check(w.Grid.CanStand(p.X, p.Y), $"jogador em ponto livre em {area}");
                var screen = w.GetCanvasTransform() * w.PlayerNode.Position;
                float bottomUi = GetViewport().GetVisibleRect().Size.Y - 390;
                Check(screen.Y > 150 && screen.Y < bottomUi, $"jogador visível na tela em {area} (y={screen.Y:0}, limite {bottomUi:0})");
                await Shot("area_" + area);

                if (area == "rota")
                {
                    w.PlayerNode.M.Lv = 12;
                    w.PlayerNode.M.Hp = w.PlayerNode.MaxHp;
                    for (int i = 0; i < 3; i++) w.DebugSpawnFoe("folha", 3, w.PlayerNode.Position + new Vector2(110 + i * 30, -20 + i * 25));
                    await Wait(0.8);
                    await Shot("rota_selvagens");
                    int before = Game.I.S.Mons.Count;
                    for (int i = 0; i < 10; i++) { w.PlayerNode.Attack(w.AutoAim()); await Wait(0.42); if (i == 2) await Shot("rota_combate"); }
                    Check(w.PlayerNode.M.Xp > 0 || w.PlayerNode.M.Lv > 12, "ganhou XP no combate");
                    w.DebugSpawnFoe("brasa", 2, w.PlayerNode.Position + new Vector2(90, 0));
                    await Wait(0.3);
                    Game.I.S.Inv["cap"] = 5;
                    w.ThrowCapsule();
                    await Wait(0.5);
                    await Shot("rota_capsula");
                    await Wait(2.5);
                    GD.Print($"SMOKE equipe {before} -> {Game.I.S.Mons.Count}");
                }
            }

            Game.I.Save();
            Check(FileAccess.FileExists(Game.SavePath), "save gravado");
            Game.I.Load();
            Check(Game.I.HasSave && Game.I.S.Mons.Count >= 4, "save recarregado");
        }
        catch (Exception e)
        {
            _problems++;
            GD.PrintErr("SMOKE EXCEÇÃO " + e);
        }
        GD.Print(_problems == 0 ? "SMOKE RESULTADO: tudo certo" : $"SMOKE RESULTADO: {_problems} problema(s)");
        GetTree().Quit(_problems == 0 ? 0 : 1);
    }
}
