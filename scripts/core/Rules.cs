using System;
using System.Collections.Generic;

namespace Capsula.Core;

/// Regras do jogo herdadas da versão web (mesmos números, para a migração ficar fiel).
public static class Rules
{
    public const int MaxLevel = 50;
    public static readonly string[] Personalities = { "Tranquilo", "Brincalhão", "Curioso", "Corajoso", "Preguiçoso", "Guloso" };

    public static double Clamp01(double v) => double.IsFinite(v) ? Math.Clamp(v, 0, 100) : 50;

    // ---------- Atributos ----------
    public static double MaxHp(MonsterData m, SpeciesDef sp) =>
        Math.Round((20 + m.Lv * 5) * (1 + (sp?.Profile.Mod("hp") ?? 0)));

    public static double MaxMp(MonsterData m) => 30 + m.Lv * 2;

    public static double BaseDamage(MonsterData m, SpeciesDef sp) =>
        (4 + m.Lv * 2) * (1 + (sp?.Profile.Mod("dmg") ?? 0));

    public static double CritChance(SpeciesDef sp) => 0.05 + (sp?.Profile.Mod("crit") ?? 0);

    public static double MoveSpeed(SpeciesDef sp) => 110 * (1 + (sp?.Profile.Mod("spd") ?? 0));

    public static int XpToNext(int lv) => 20 * lv;

    /// Soma XP e sobe de nível. Retorna quantos níveis subiu.
    public static int GainXp(MonsterData m, int amount, SpeciesDef sp)
    {
        if (amount <= 0 || m.Lv >= MaxLevel) return 0;
        int ups = 0;
        m.Xp += amount;
        while (m.Lv < MaxLevel && m.Xp >= XpToNext(m.Lv))
        {
            m.Xp -= XpToNext(m.Lv);
            m.Lv++;
            ups++;
        }
        if (m.Lv >= MaxLevel) m.Xp = 0;
        if (ups > 0) m.Hp = MaxHp(m, sp); // subir de nível cura
        return ups;
    }

    // ---------- Elementos ----------
    public static double ElementMult(string atkType, string defType, Dictionary<string, List<string>> adv)
    {
        if (adv.TryGetValue(atkType, out var a) && a.Contains(defType)) return 1.5;
        if (adv.TryGetValue(defType, out var d) && d.Contains(atkType)) return 0.7;
        return 1.0;
    }

    // ---------- Selvagens ----------
    public static readonly (string id, string label, double hp, double dmg, double xp, double capBonus)[] Ranks =
    {
        ("common", "", 1.0, 1.0, 1.0, 0.0),
        ("rare", "Raro", 1.6, 1.25, 1.8, -0.05),
        ("elite", "Elite", 2.4, 1.5, 3.0, -0.10),
    };

    public static int RollRank(double roll) => roll < 0.04 ? 2 : roll < 0.18 ? 1 : 0;

    public static double FoeMaxHp(int lv, int rank) => Math.Round((14 + lv * 6) * Ranks[rank].hp);
    public static double FoeDamage(int lv, int rank) => (3 + lv * 1.2) * Ranks[rank].dmg;
    public static int FoeXp(int lv, int rank) => (int)Math.Round((10 + lv * 5) * Ranks[rank].xp);
    public static int FoeGold(int lv, Random rng) => 1 + lv / 2 + rng.Next(0, 3);

    /// Chance de captura: maior com o selvagem fraco; nunca 0 nem 100%.
    public static double CaptureChance(double hp, double maxHp, int rank, bool stunned)
    {
        if (maxHp <= 0) return 0;
        double missing = 1 - Math.Clamp(hp / maxHp, 0, 1);
        double c = 0.10 + missing * 0.70 + (stunned ? 0.10 : 0) + Ranks[rank].capBonus;
        return Math.Clamp(c, 0.05, 0.95);
    }

    // ---------- Necessidades (habitat) ----------
    /// Aplica o passar do tempo (em minutos de jogo). Dormindo recupera energia.
    public static void Decay(MonsterData m, double minutes)
    {
        if (minutes <= 0) return;
        m.Fome = Clamp01(m.Fome - 0.9 * minutes);
        if (m.Dorme)
        {
            m.Energia = Clamp01(m.Energia + 2.5 * minutes);
            if (m.Energia >= 100) m.Dorme = false;
        }
        else
        {
            m.Energia = Clamp01(m.Energia - 0.5 * minutes);
            double sad = m.Fome < 25 ? 1.2 : 0.6;
            m.Alegria = Clamp01(m.Alegria - sad * minutes);
        }
    }

    /// Humor para escolher a pose do sprite.
    public static string Mood(MonsterData m)
    {
        if (m.Dorme) return "sleep";
        if (m.Fome < 25 || m.Alegria < 25 || m.Energia < 15) return "sad";
        if (m.Alegria > 75 && m.Fome > 50) return "happy";
        return "ok";
    }

    public static double Wellbeing(MonsterData m) => (m.Fome + m.Alegria + m.Energia) / 300.0;
}
