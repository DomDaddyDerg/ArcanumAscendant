
using System;
using System.Collections.Generic;
using System.Threading;

namespace ArcanumAscendant.Features.Construction;

public sealed class ConstructionExecutionContext
{
    [ThreadStatic]
    private static ConstructionExecutionContext? current;

    private readonly Queue<FortressConstructionApproval> plans;

    private int executionStarted;

    public static ConstructionExecutionContext? Current =>
        current;

    public int RemainingPlans => plans.Count;

    public ConstructionExecutionContext(
        IEnumerable<FortressConstructionApproval> approvedPlans)
    {
        ArgumentNullException.ThrowIfNull(approvedPlans);

        plans = new Queue<FortressConstructionApproval>();

        foreach (var approval in approvedPlans)
        {
            if (!approval.Plan.Allowed)
            {
                throw new ArgumentException(
                    "Only approved construction plans are permitted.",
                    nameof(approvedPlans));
            }

            plans.Enqueue(approval);
        }
    }

    public FortressConstructionPlan? TakeMatching(
        string playerUid,
        float level,
        float size,
        string? requestedRadius,
        string? requestedHeight = null,
        string? requestedThickness = null)
    {
        if (!ReferenceEquals(current, this))
        {
            return null;
        }

        if (plans.Count == 0)
        {
            return null;
        }

        var approval = plans.Peek();

        if (!approval.Matches(
            playerUid,
            level,
            size,
            requestedRadius,
            requestedHeight,
            requestedThickness))
        {
            return null;
        }

        return plans.Dequeue().Plan;
    }

    public void Execute(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (Interlocked.Exchange(ref executionStarted, 1) != 0)
        {
            throw new InvalidOperationException(
                "This construction context has already been executed.");
        }

        var previous = current;

        current = this;

        try
        {
            action();
        }
        finally
        {
            plans.Clear();
            current = previous;
        }
    }
}
