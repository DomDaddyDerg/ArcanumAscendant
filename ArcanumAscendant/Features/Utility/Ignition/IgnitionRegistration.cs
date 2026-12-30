using ArcanumAscendant.Features.SpellFramework.Registration;
using ArcanumAscendant.Features.SpellFramework.Visuals;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal static class IgnitionRegistration
{
    public static SpellRegistration Create()
    {
        return new SpellRegistration(
            IgnitionMetadata.Definition,

            CreateServerHandler:
                (api, serverType, travelController) =>
                {
                    var adapter =
                        new NativeIgnitionAdapter(
                            serverType);

                    var visuals =
                        new NativeTravelingSpellVisualAdapter(
                            serverType,
                            IgnitionVisualEvents.All);

                    return new IgnitionEffectHandler(
                        api,
                        adapter,
                        visuals,
                        travelController);
                },

            Visuals:
                new TravelingSpellVisualRegistration(
                    IgnitionVisualEvents.All,

                    CreateRenderer: () =>
                        new IgnitionSpellRenderer(
                            new NativeFlameRenderer())));
    }
}