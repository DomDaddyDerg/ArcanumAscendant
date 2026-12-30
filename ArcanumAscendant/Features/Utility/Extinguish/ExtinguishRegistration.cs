using ArcanumAscendant.Features.SpellFramework.Registration;
using ArcanumAscendant.Features.SpellFramework.Visuals;

namespace ArcanumAscendant.Features.Utility.Extinguish;

internal static class ExtinguishRegistration
{
    public static SpellRegistration Create()
    {
        return new SpellRegistration(
            ExtinguishMetadata.Definition,

            CreateServerHandler:
                (api, serverType, travelController) =>
                {
                    var adapter =
                        new NativeExtinguishAdapter(
                            serverType);

                    var visuals =
                        new NativeTravelingSpellVisualAdapter(
                            serverType,
                            ExtinguishVisualEvents.All);

                    return new ExtinguishEffectHandler(
                        api,
                        adapter,
                        visuals,
                        travelController);
                },

            Visuals:
                new TravelingSpellVisualRegistration(
                    ExtinguishVisualEvents.All,

                    CreateRenderer: () =>
                        new ExtinguishSpellRenderer(
                            new NativeWaterRenderer())));
    }
}
