using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Config;
using CounterStrikeSharp.API.Modules.Utils;
using Microsoft.Extensions.Logging;
using Vector = CounterStrikeSharp.API.Modules.Utils.Vector;

namespace HNSFreeze;

[MinimumApiVersion(298)]
public sealed class HNSFreezePlugin : BasePlugin, IPluginConfig<HNSFreezeConfig>
{
    public override string ModuleName => "HNS Freeze";
    public override string ModuleVersion => "0.1.0";
    public override string ModuleAuthor => "lhunter3";
    public override string ModuleDescription => "Freeze decoy, no-flash and no-smoke for Hide and Seek.";

    private static readonly string ChatPrefix = $" {ChatColors.Blue}[Freeze]{ChatColors.Default}";

    private FreezeManager _freeze = null!;

    public HNSFreezeConfig Config { get; set; } = new();

    public void OnConfigParsed(HNSFreezeConfig config)
    {
        var errors = config.Validate();
        if (errors.Count > 0)
            throw new InvalidOperationException($"Invalid {ModuleName} config: {string.Join(" ", errors)}");

        if (config.Version < HNSFreezeConfig.CurrentVersion)
            Logger.LogWarning("Config version {Old} is older than {Current}; missing keys use defaults.",
                config.Version, HNSFreezeConfig.CurrentVersion);

        Config = config;
    }

    public override void Load(bool hotReload)
    {
        _freeze = new FreezeManager(this);

        RegisterListener<Listeners.OnMapStart>(_ => _freeze.ResetForNewMap());

        if (File.Exists(Path.Combine(ModuleDirectory, "config.json")))
            Logger.LogWarning("Legacy plugins/HNSFreeze/config.json is ignored. Settings now live in configs/plugins/HNSFreeze/HNSFreeze.json.");
    }

    public override void Unload(bool hotReload)
    {
        // Restore any frozen pawns so a reload/unload never leaves players stuck.
        _freeze.UnfreezeAll();
    }

    [GameEventHandler]
    public HookResult OnDecoyStarted(EventDecoyStarted @event, GameEventInfo info)
    {
        if (!Config.FreezeEnabled)
            return HookResult.Continue;

        var center = new Vector(@event.X, @event.Y, @event.Z);

        var decoy = Utilities.GetEntityFromIndex<CBaseEntity>(@event.Entityid);
        if (decoy is not null && decoy.IsValid)
            decoy.Remove();

        FreezeRing.Draw(this, center, Config.FreezeRadius, Config.RingSegments, Config.RingWidth, Config.FreezeDuration);

        var radiusSquared = Config.FreezeRadius * Config.FreezeRadius;

        foreach (var player in Utilities.GetPlayers())
        {
            if (player.Connected != PlayerConnectedState.PlayerConnected ||
                player.TeamNum != Config.FreezeTeam ||
                !player.PawnIsAlive)
                continue;

            var origin = player.PlayerPawn.Value?.AbsOrigin;
            if (origin is null || DistanceSquared(center, origin) > radiusSquared)
                continue;

            if (!_freeze.TryFreeze(player, Config.FreezeDuration, Config.FreezeInvulnerable))
                continue;

            if (Config.FreezeAnnounce)
                Server.PrintToChatAll($"{ChatPrefix} {ChatColors.Green}{player.PlayerName}{ChatColors.Default} is frozen for {ChatColors.Red}{Config.FreezeDuration:0.#}{ChatColors.Default} seconds.");
        }

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerBlind(EventPlayerBlind @event, GameEventInfo info)
    {
        if (!Config.NoFlashEnabled)
            return HookResult.Continue;

        var player = @event.Userid;
        if (player is null || !player.IsValid || player.TeamNum != Config.NoFlashTeam)
            return HookResult.Continue;

        var pawn = player.PlayerPawn.Value;
        if (pawn is not null && pawn.IsValid)
            pawn.BlindUntilTime = Server.CurrentTime;

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnSmokeDetonate(EventSmokegrenadeDetonate @event, GameEventInfo info)
    {
        if (!Config.NoSmokeEnabled)
            return HookResult.Continue;

        var smoke = Utilities.GetEntityFromIndex<CBaseEntity>(@event.Entityid);
        if (smoke is not null && smoke.IsValid)
            smoke.Remove();

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerDeath(EventPlayerDeath @event, GameEventInfo info)
    {
        if (@event.Userid is { IsValid: true } player)
            _freeze.Unfreeze(player.Slot);
        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerDisconnect(EventPlayerDisconnect @event, GameEventInfo info)
    {
        if (@event.Userid is { IsValid: true } player)
            _freeze.Forget(player.Slot);
        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnRoundStart(EventRoundStart @event, GameEventInfo info)
    {
        _freeze.UnfreezeAll();
        return HookResult.Continue;
    }

    [ConsoleCommand("css_hnsfreeze_reload", "Reload the HNS Freeze config.")]
    [RequiresPermissions("@css/config")]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_AND_SERVER)]
    public void OnReloadCommand(CCSPlayerController? caller, CommandInfo command)
    {
        try
        {
            var name = Path.GetFileNameWithoutExtension(ModulePath);
            OnConfigParsed(ConfigManager.Load<HNSFreezeConfig>(name));
            command.ReplyToCommand($"[{ModuleName}] Config reloaded.");
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Config reload failed; keeping previous config.");
            command.ReplyToCommand($"[{ModuleName}] Reload failed, previous config kept: {ex.Message}");
        }
    }

    private static float DistanceSquared(Vector a, Vector b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        var dz = a.Z - b.Z;
        return dx * dx + dy * dy + dz * dz;
    }
}
