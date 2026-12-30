using System;
using ArcanumAscendant.Configuration;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using ArcanumAscendant.Features.Construction;
using ArcanumAscendant.Features.Spellcraft;
using ArcanumAscendant.Features.SpellFramework;
using ArcanumAscendant.Features.SpellFramework.Visuals;
using ArcanumAscendant.Infrastructure.Lifecycle;

namespace ArcanumAscendant;

public class ArcanumAscendantModSystem : ModSystem
{
    private const string ConfigFileName =
        "arcanumascendant-server.json";
    private readonly CleanupScope cleanup = new();

    private bool started;
    private bool serverStarted;
    private bool baseDisposed;

    public AscendantConfig Config { get; private set; } = new();



    public override void Start(ICoreAPI api)
    {
        if (started)
        {
            return;
        }

        started = true;

        try
        {
            base.Start(api);

            cleanup.Add(
                () => SpellFrameworkPatches.Remove(this));

            SpellFrameworkPatches.Apply(api, this);

            if (api.Side == EnumAppSide.Client)
            {
                cleanup.Add(
                    () => TravelingSpellVisualPatches.Remove(this));

                TravelingSpellVisualPatches.Apply(api, this);
            }

            cleanup.Add(
                () => SpellcraftPatches.Remove(this));

            SpellcraftPatches.Apply(api, this);

            api.Logger.Notification(
                $"[Arcanum Ascendant] Initialization completed on {api.Side}.");
        }
        catch (Exception ex)
        {
            RollbackInitialization(ex);

            throw;
        }
    }


    public override void StartServerSide(ICoreServerAPI api)
    {
        if (serverStarted)
        {
            return;
        }

        serverStarted = true;

        try
        {
            base.StartServerSide(api);

            SpellFrameworkPatches.RegisterServerEffects(
                api,
                this);

            LoadConfiguration(api);

            cleanup.Add(
                () => ConstructionPatches.Remove(this));

            ConstructionPatches.Apply(
                api,
                Config.Construction,
                this);
        }
        catch (Exception ex)
        {
            RollbackInitialization(ex);

            throw;
        }
    }
    private void RollbackInitialization(Exception originalError)
    {
        try
        {
            Dispose();
        }
        catch (Exception cleanupError)
        {
            throw new AggregateException(
                "Arcanum Ascendant initialization and " +
                "rollback failed.",
                originalError,
                cleanupError);
        }
    }
    private void LoadConfiguration(ICoreServerAPI api)
    {
        try
        {
            Config = api.LoadModConfig<AscendantConfig>(
                ConfigFileName
            ) ?? new AscendantConfig();

            Config.Validate();

            api.StoreModConfig(Config, ConfigFileName);

            api.Logger.Notification(
                "[Arcanum Ascendant] Server configuration loaded."
            );

            api.Logger.Notification(
                $"[Arcanum Ascendant] Construction enabled: " +
                $"{Config.Construction.Enabled}"
            );

            api.Logger.Notification(
                $"[Arcanum Ascendant] Maximum fortress radius: " +
                $"{Config.Construction.MaxFortressRadius}"
            );

            api.Logger.Notification(
                $"[Arcanum Ascendant] Fortress radius multiplier: " +
                $"{Config.Construction.FortressRadiusMultiplier}"
            );

            api.Logger.Notification(
                $"[Arcanum Ascendant] Maximum construction blocks: " +
                $"{Config.Construction.MaxConstructionBlocks}");
        }
        catch (Exception ex)
        {
            Config = new AscendantConfig();
            Config.Construction.Enabled = false;

            api.Logger.Error(
                $"[Arcanum Ascendant] Failed to load configuration: {ex}"
            );

            api.Logger.Warning(
                "[Arcanum Ascendant] Construction expansion disabled."
            );
        }
    }

    public override double ExecuteOrder()
    {
        return 0.05;
    }
    public override void Dispose()
    {
        cleanup.Dispose();

        if (!baseDisposed)
        {
            base.Dispose();

            baseDisposed = true;
        }
    }
}