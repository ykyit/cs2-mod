using System.Text.Json;
using System.Text.Json.Serialization;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using Microsoft.Extensions.Logging;

namespace NeferitBotAI;

[MinimumApiVersion(80)]
public sealed class NeferitBotAI : BasePlugin
{
    public override string ModuleName => "NEFERIT BOT AI";
    public override string ModuleVersion => "0.1.0-alpha";
    public override string ModuleAuthor => "NEFERIT";
    public override string ModuleDescription => "Configurable offline T-side bot orchestration for A-site practice";

    private readonly JsonSerializerOptions _json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private PluginConfig _config = new();
    private string ConfigDir => Path.Combine(ModuleDirectory, "configs");
    private string MainConfigPath => Path.Combine(ConfigDir, "neferit.json");

    public override void Load(bool hotReload)
    {
        Directory.CreateDirectory(ConfigDir);
        Directory.CreateDirectory(Path.Combine(ConfigDir, "profiles"));
        Directory.CreateDirectory(Path.Combine(ConfigDir, "maps"));
        LoadConfig();
        Logger.LogInformation("NEFERIT BOT AI {Version} loaded. Profile={Profile}, custom={Custom}", ModuleVersion, _config.ActiveProfile, _config.CustomDifficulty);
    }

    private static void Reply(CCSPlayerController? player, string message)
    {
        if (player is { IsValid: true }) player.PrintToChat($"\x04[NEFERIT]\x01 {message}");
        else Server.PrintToConsole($"[NEFERIT] {message}");
    }

    [ConsoleCommand("css_neferit", "NEFERIT BOT AI help")]
    public void Help(CCSPlayerController? p, CommandInfo c) => Reply(p,
        "Commands: !neferit_profile Pro | !neferit_apply | !neferit_bots 10 | !neferit_status. Console: css_neferit_*");

    private void LoadConfig()
    {
        if (!File.Exists(MainConfigPath))
        {
            _config = PluginConfig.CreateDefault();
            SaveConfig();
            return;
        }
        try { _config = JsonSerializer.Deserialize<PluginConfig>(File.ReadAllText(MainConfigPath), _json) ?? PluginConfig.CreateDefault(); }
        catch (Exception ex) { Logger.LogError(ex, "Could not read config; restoring defaults"); _config = PluginConfig.CreateDefault(); SaveConfig(); }
    }

    private void SaveConfig()
    {
        Directory.CreateDirectory(ConfigDir);
        File.WriteAllText(MainConfigPath, JsonSerializer.Serialize(_config, _json));
    }

    [ConsoleCommand("css_neferit_profile", "Set bot difficulty profile")]
    public void SetProfile(CCSPlayerController? p, CommandInfo c)
    {
        if (c.ArgCount < 2) { Reply(p, "Usage: css_neferit_profile Pro"); return; }
        var name = c.GetArg(1);
        var profilePath = Path.Combine(ConfigDir, "profiles", name + ".json");
        if (!File.Exists(profilePath)) { Reply(p, $"Profile '{name}' not found. Available: Rookie, Skilled, Expert, Pro, Elite, Terminator (also Casual, Advanced)."); return; }
        try
        {
            _config = JsonSerializer.Deserialize<PluginConfig>(File.ReadAllText(profilePath), _json) ?? _config;
            _config.ActiveProfile = name;
            _config.CustomDifficulty = false;
            SaveConfig();
            Reply(p, $"Profile {name} loaded. Run css_neferit_apply.");
        }
        catch (Exception ex) { Logger.LogError(ex, "Profile load failed"); Reply(p, "Could not load profile; see server log."); }
    }

    [ConsoleCommand("css_neferit_custom", "Toggle custom difficulty")]
    public void ToggleCustom(CCSPlayerController? p, CommandInfo c)
    {
        if (c.ArgCount < 2 || !bool.TryParse(c.GetArg(1), out var enabled)) { Reply(p, "Usage: css_neferit_custom true|false"); return; }
        _config.CustomDifficulty = enabled; SaveConfig(); Reply(p, $"Custom difficulty: {enabled}. Run css_neferit_apply.");
    }

    [ConsoleCommand("css_neferit_set", "Set a custom bot parameter")]
    public void SetValue(CCSPlayerController? p, CommandInfo c)
    {
        if (c.ArgCount < 3) { Reply(p, "Usage: css_neferit_set accuracy 75 (supported: accuracy, reactionMs, aimSpeed, headChance, bodyChance, recoilControl, burstControl, longRange, movingTarget, missChance, detectionRange, fov, soundAwareness, prefire, counterStrafe, coverUse, reposition, teamPlay, retreat, bombDefense, smokeUse, flashUse, heUse, molotovUse)"); return; }
        var key = c.GetArg(1);
        if (!int.TryParse(c.GetArg(2), out var value)) { Reply(p, "Value must be an integer."); return; }
        var limits = new Dictionary<string, (int Min, int Max)>(StringComparer.OrdinalIgnoreCase)
        {
            ["accuracy"]=(1,100), ["reactionMs"]=(100,700), ["aimSpeed"]=(1,100), ["headChance"]=(0,100), ["bodyChance"]=(0,100), ["recoilControl"]=(0,100), ["burstControl"]=(0,100), ["longRange"]=(0,100), ["movingTarget"]=(0,100), ["missChance"]=(0,100), ["detectionRange"]=(100,5000), ["fov"]=(30,180), ["soundAwareness"]=(0,100), ["prefire"]=(0,100), ["counterStrafe"]=(0,100), ["coverUse"]=(0,100), ["reposition"]=(0,100), ["teamPlay"]=(0,100), ["retreat"]=(0,100), ["bombDefense"]=(0,100), ["smokeUse"]=(0,100), ["flashUse"]=(0,100), ["heUse"]=(0,100), ["molotovUse"]=(0,100)
        };
        if (!limits.TryGetValue(key, out var range)) { Reply(p, "Unknown field. Run css_neferit_set without arguments for supported fields."); return; }
        value = Math.Clamp(value, range.Min, range.Max);
        var s = _config.Settings;
        switch (key.ToLowerInvariant())
        {
            case "accuracy": s.Accuracy=value; break; case "reactionms": s.ReactionMs=value; break; case "aimspeed": s.AimSpeed=value; break;
            case "headchance": s.HeadChance=value; break; case "bodychance": s.BodyChance=value; break; case "recoilcontrol": s.RecoilControl=value; break;
            case "burstcontrol": s.BurstControl=value; break; case "longrange": s.LongRange=value; break; case "movingtarget": s.MovingTarget=value; break;
            case "misschance": s.MissChance=value; break; case "detectionrange": s.DetectionRange=value; break; case "fov": s.Fov=value; break;
            case "soundawareness": s.SoundAwareness=value; break; case "prefire": s.Prefire=value; break; case "counterstrafe": s.CounterStrafe=value; break;
            case "coveruse": s.CoverUse=value; break; case "reposition": s.Reposition=value; break; case "teamplay": s.TeamPlay=value; break;
            case "retreat": s.Retreat=value; break; case "bombdefense": s.BombDefense=value; break; case "smokeuse": s.SmokeUse=value; break;
            case "flashuse": s.FlashUse=value; break; case "heuse": s.HeUse=value; break; case "molotovuse": s.MolotovUse=value; break;
        }
        _config.CustomDifficulty = true; SaveConfig(); Reply(p, $"{key}={value} saved. Apply with css_neferit_apply.");
    }

    [ConsoleCommand("css_neferit_bots", "Set T bot count (0-10)")]
    public void SetBotCount(CCSPlayerController? p, CommandInfo c)
    {
        if (c.ArgCount < 2 || !int.TryParse(c.GetArg(1), out var count)) { Reply(p, "Usage: css_neferit_bots 10"); return; }
        _config.BotCount = Math.Clamp(count, 0, 10); SaveConfig();
        Server.ExecuteCommand($"bot_quota {_config.BotCount}");
        Server.ExecuteCommand("bot_quota_mode fill");
        Reply(p, $"T bot quota set to {_config.BotCount}. If teams do not fill correctly, check mp_limitteams and bot_join_team.");
    }

    [ConsoleCommand("css_neferit_apply", "Apply active profile and server settings")]
    public void Apply(CCSPlayerController? p, CommandInfo c)
    {
        var s = _config.Settings;
        var engineDifficulty = s.Accuracy switch { < 25 => 0, < 45 => 1, < 75 => 2, _ => 3 };
        Server.ExecuteCommand("bot_kick");
        Server.ExecuteCommand("mp_limitteams 0");
        Server.ExecuteCommand("mp_autoteambalance 0");
        Server.ExecuteCommand("bot_join_team T");
        Server.ExecuteCommand($"bot_difficulty {engineDifficulty}");
        Server.ExecuteCommand($"bot_quota {_config.BotCount}");
        Server.ExecuteCommand("bot_quota_mode fill");
        Server.ExecuteCommand("bot_allow_grenades 1");
        Server.ExecuteCommand("bot_defer_to_human_goals 0");
        Server.ExecuteCommand("bot_defer_to_human_items 0");
        Server.ExecuteCommand("mp_freezetime 5");
        Server.ExecuteCommand("mp_buytime 30");
        Server.ExecuteCommand("mp_startmoney 16000");
        Server.ExecuteCommand("mp_c4timer 40");
        Server.ExecuteCommand("mp_ignore_round_win_conditions 0");
        Server.ExecuteCommand("mp_restartgame 1");
        SaveConfig();
        Reply(p, $"Applied {_config.ActiveProfile} (engine bot_difficulty={engineDifficulty}), quota={_config.BotCount}. Custom parameters are stored; see STATUS for API limitations.");
    }

    [ConsoleCommand("css_neferit_reset", "Reset configuration to defaults")]
    public void Reset(CCSPlayerController? p, CommandInfo c)
    {
        _config = PluginConfig.CreateDefault(); SaveConfig(); Reply(p, "Defaults restored. Run css_neferit_apply.");
    }

    [ConsoleCommand("css_neferit_save", "Save current configuration")]
    public void SaveCommand(CCSPlayerController? p, CommandInfo c) { SaveConfig(); Reply(p, "Configuration saved."); }

    [ConsoleCommand("css_neferit_status", "Show current profile and feature limitations")]
    public void Status(CCSPlayerController? p, CommandInfo c)
    {
        Reply(p, $"NEFERIT {_config.ActiveProfile}; custom={_config.CustomDifficulty}; bots={_config.BotCount}; map={Server.MapName}.");
        Reply(p, "Applied by this build: profile persistence, bot quota/team/server rules, stock bot difficulty, grenade allowance.");
        Reply(p, "Not yet autonomous: custom aim/reaction/FOV, dynamic cover/angle checks, smart grenade decisions, route navigation and A-only objective brain. These need engine-level BotController control plus validated map nav/replay assets.");
    }
}

public sealed class PluginConfig
{
    public string ActiveProfile { get; set; } = "Pro";
    public bool CustomDifficulty { get; set; }
    public int BotCount { get; set; } = 10;
    public BotSettings Settings { get; set; } = new();
    public static PluginConfig CreateDefault() => new() { ActiveProfile="Pro", BotCount=10, Settings=BotSettings.Pro() };
}

public sealed class BotSettings
{
    public int Accuracy { get; set; } = 78; public int ReactionMs { get; set; } = 230; public int AimSpeed { get; set; } = 70;
    public int HeadChance { get; set; } = 35; public int BodyChance { get; set; } = 55; public int RecoilControl { get; set; } = 70; public int BurstControl { get; set; } = 75;
    public int LongRange { get; set; } = 70; public int MovingTarget { get; set; } = 65; public int MissChance { get; set; } = 18;
    public int DetectionRange { get; set; } = 2200; public int Fov { get; set; } = 110; public int SoundAwareness { get; set; } = 70;
    public int Prefire { get; set; } = 55; public int CounterStrafe { get; set; } = 70; public int CoverUse { get; set; } = 70; public int Reposition { get; set; } = 65;
    public int TeamPlay { get; set; } = 80; public int Retreat { get; set; } = 45; public int BombDefense { get; set; } = 75;
    public int SmokeUse { get; set; } = 70; public int FlashUse { get; set; } = 75; public int HeUse { get; set; } = 60; public int MolotovUse { get; set; } = 60;
    public static BotSettings Pro() => new();
}
