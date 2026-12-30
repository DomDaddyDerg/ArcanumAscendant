using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.SpellFramework;

internal sealed class SpellEffectDispatcher
{
    private readonly SpellEffectRegistry registry;
    private readonly ILogger logger;

    private readonly FieldInfo playerField;
    private readonly FieldInfo slotField;
    private readonly FieldInfo sessionField;

    private readonly FieldInfo spellIdField;
    private readonly FieldInfo effectField;

    private readonly FieldInfo effectTypeField;
    private readonly FieldInfo rangeField;

    public SpellEffectDispatcher(
        SpellEffectRegistry registry,
        ILogger logger,
        Type stateType,
        Type spellType)
    {
        this.registry = registry;
        this.logger = logger;

        playerField = RequireField(stateType, "Player");
        slotField = RequireField(stateType, "Slot");
        sessionField = RequireField(stateType, "Id");

        spellIdField = RequireField(spellType, "Id");
        effectField = RequireField(spellType, "Effect");

        Type effectType = effectField.FieldType;

        effectTypeField = RequireField(effectType, "Type");
        rangeField = RequireField(effectType, "MaxRangeBlocks");
    }

    public bool AllowNativeExecution(
        object nativeServer,
        object state,
        object spell,
        float power)
    {
        object? effect = effectField.GetValue(spell);

        if (effect is null)
        {
            logger.Error(
                "[Arcanum Ascendant] Spell execution blocked: " +
                "missing effect definition.");

            return false;
        }

        string? effectId =
            effectTypeField.GetValue(effect) as string;

        if (string.IsNullOrWhiteSpace(effectId))
        {
            logger.Error(
                "[Arcanum Ascendant] Spell execution blocked: " +
                "missing effect identifier.");

            return false;
        }

        // Native effects remain untouched.
        if (!SpellEffectRegistry.IsCustomEffect(effectId))
        {
            return true;
        }

        // Custom effects must never fall through
        // into native execution.
        try
        {
            if (!registry.TryGet(effectId!, out var handler))
            {
                logger.Error(
                    $"[Arcanum Ascendant] Unregistered " +
                    $"custom effect blocked: {effectId}");

                return false;
            }

            var player =
                playerField.GetValue(state) as IServerPlayer
                ?? throw new InvalidOperationException(
                    "Unable to resolve spell caster.");

            string spellId =
                spellIdField.GetValue(spell) as string
                ?? throw new InvalidOperationException(
                    "Unable to resolve spell identifier.");

            int slot = (int)slotField.GetValue(state)!;
            int sessionId = (int)sessionField.GetValue(state)!;

            float maxRange = Convert.ToSingle(
                rangeField.GetValue(effect));

            if (!float.IsFinite(power) ||
                !float.IsFinite(maxRange) ||
                power <= 0 ||
                maxRange <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid spell power or range.");
            }

            var context = new SpellExecutionContext(
                nativeServer,
                player,
                spellId,
                effectId!,
                slot,
                sessionId,
                power,
                maxRange);

            handler.Execute(context);
        }
        catch (Exception ex)
        {
            logger.Error(
                $"[Arcanum Ascendant] Custom effect " +
                $"execution failed: {effectId}: {ex}");
        }

        return false;
    }

    private static FieldInfo RequireField(
        Type type,
        string name)
    {
        return AccessTools.Field(type, name)
            ?? throw new MissingFieldException(
                type.FullName,
                name);
    }
}