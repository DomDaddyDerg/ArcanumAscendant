using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json;
using Vintagestory.API.Common;

namespace ArcanumAscendant.Features.SpellFramework;

internal static class SpellDefinitionLoader
{
    private const string ResourcePrefix =
        "ArcanumAscendant.assets.arcanumascendant.spells.";

    public static object Load(
        ICoreAPI api,
        string definitionName,
        Type spellType)
    {
        string resourceName =
            $"{ResourcePrefix}{definitionName}.json";

        Assembly assembly =
            typeof(SpellDefinitionLoader).Assembly;

        using Stream stream =
            assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException(
                $"Embedded spell definition not found: " +
                resourceName);

        using var reader = new StreamReader(stream);

        string json = reader.ReadToEnd();

        object spell = JsonConvert.DeserializeObject(
            json,
            spellType)
            ?? throw new InvalidDataException(
                $"Unable to deserialize spell: {resourceName}");

        FieldInfo idField =
            AccessTools.Field(spellType, "Id")
            ?? throw new MissingFieldException(
                "Epic.Spell.Id");

        string id = idField.GetValue(spell) as string
            ?? throw new InvalidDataException(
                $"Missing spell identifier: {resourceName}");

        if (!id.StartsWith(
                "ascendant_",
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                $"Invalid Ascendant spell identifier: {id}");
        }

        MethodInfo validateMethod =
            AccessTools.Method(
                spellType,
                "Validate",
                Type.EmptyTypes)
            ?? throw new MissingMethodException(
                "Epic.Spell.Validate");

        validateMethod.Invoke(spell, null);

        api.Logger.Notification(
            $"[Arcanum Ascendant] Validated spell " +
            $"definition: {id}");

        return spell;
    }
}