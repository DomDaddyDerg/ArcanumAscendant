using System;
using System.Collections.Generic;
using System.Linq;

namespace ArcanumAscendant.Features.SpellFramework.Registration;

internal sealed class SpellRecognitionRules
{
    private readonly HashSet<string> anchors;

    public SpellRecognitionRules(
        IEnumerable<string> anchors)
    {
        ArgumentNullException.ThrowIfNull(anchors);

        this.anchors = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (string anchor in anchors)
        {
            if (string.IsNullOrWhiteSpace(anchor))
            {
                throw new ArgumentException(
                    "Recognition anchors cannot be empty.",
                    nameof(anchors));
            }

            if (anchor.Any(char.IsWhiteSpace))
            {
                throw new ArgumentException(
                    "Recognition anchors must be single words.",
                    nameof(anchors));
            }

            this.anchors.Add(anchor);
        }

        if (this.anchors.Count == 0)
        {
            throw new ArgumentException(
                "At least one recognition anchor is required.",
                nameof(anchors));
        }
    }

    public bool Allows(
        IReadOnlyList<string> speech)
    {
        ArgumentNullException.ThrowIfNull(speech);

        return speech.Any(anchors.Contains);
    }
}