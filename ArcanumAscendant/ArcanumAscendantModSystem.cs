using System;
using ArcanumAscendant.Configuration;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using ArcanumAscendant.Features.Construction;
using ArcanumAscendant.Features.Spellcraft;
namespace ArcanumAscendant;

public class ArcanumAscendantModSystem : ModSystem
{
    private const string ConfigFileName =
        "arcanumascendant-server.json";

    public AscendantConfig Config { get; private set; } = new();
    

    public override void Start(ICoreAPI api)
    {
        base.Start(api);

        SpellcraftPatches.Apply(api);

        api.Logger.Notification(
            $"[Arcanum Ascendant] Successfully initialized on {api.Side}.");
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        base.StartServerSide(api);

        LoadConfiguration(api);

        ConstructionPatches.Apply(
            api,
            Config.Construction
        );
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
        try
        {
            ConstructionPatches.Remove();
        }
        finally
        {
            try
            {
                SpellcraftPatches.Remove();
            }
            finally
            {
                base.Dispose();
            }
        }
    }

}