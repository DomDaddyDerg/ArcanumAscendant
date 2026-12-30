using System;
using System.Collections.Generic;
using ArcanumAscendant.Features.SpellFramework.Registration;

namespace ArcanumAscendant.Features.Spellcraft;

public static class AscendantVerseRecognition
{
    public static bool Allows(
        string spellId,
        IReadOnlyList<string> speech)
    {
        ArgumentNullException.ThrowIfNull(spellId);
        ArgumentNullException.ThrowIfNull(speech);

        // Do not interfere with native or saved spells.
        if (!spellId.StartsWith(
            "ascendant_",
            StringComparison.Ordinal))
        {
            return true;
        }

        // Unknown Ascendant spells remain ineligible.
        if (!SpellMetadataCatalog.TryGet(
                spellId,
                out var metadata) ||
            metadata is null)
        {
            return false;
        }

        return metadata.Recognition.Allows(speech);
    }
}