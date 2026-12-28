
using System;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public class ConstructionExecutionContextTests
{
    private static FortressConstructionApproval CreateApproval(
        string playerUid = "player-1",
        float level = 2f,
        float size = 1f,
        string? requestedRadius = "24")
    {
        var plan = new FortressConstructionPlan(
            true,
            24,
            3,
            817,
            250,
            438.5,
            null);

        return new FortressConstructionApproval(
            playerUid,
            level,
            size,
            requestedRadius,
            plan);
    }

    [Fact]
    public void MatchingApprovalReturnsApprovedPlan()
    {
        var approval = CreateApproval();
        var context = new ConstructionExecutionContext(
            new[] { approval });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f, "24");

            Assert.Same(approval.Plan, plan);
            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData("player-2", 2f, 1f, "24")]
    [InlineData("player-1", 3f, 1f, "24")]
    [InlineData("player-1", 2f, 1.5f, "24")]
    [InlineData("player-1", 2f, 1f, "12")]
    [InlineData("player-1", 2f, 1f, null)]
    public void MismatchedApprovalCannotBeConsumed(
        string playerUid,
        float level,
        float size,
        string? requestedRadius)
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                playerUid, level, size, requestedRadius);

            Assert.Null(plan);
            Assert.Equal(1, context.RemainingPlans);
        });
    }

    [Fact]
    public void ApprovalCannotBeConsumedTwice()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            Assert.NotNull(context.TakeMatching(
                "player-1", 2f, 1f, "24"));

            Assert.Null(context.TakeMatching(
                "player-1", 2f, 1f, "24"));
        });
    }

    [Fact]
    public void ApprovalCannotBeConsumedOutsideExecution()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        Assert.Null(context.TakeMatching(
            "player-1", 2f, 1f, "24"));

        Assert.Equal(1, context.RemainingPlans);
    }

    [Fact]
    public void ContextCannotExecuteTwice()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() => { });

        Assert.Throws<InvalidOperationException>(
            () => context.Execute(() => { }));
    }

    [Fact]
    public void ContextIsClearedAfterExecution()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            Assert.Same(
                context,
                ConstructionExecutionContext.Current);
        });

        Assert.Null(ConstructionExecutionContext.Current);
        Assert.Equal(0, context.RemainingPlans);
    }

    [Fact]
    public void ContextIsClearedAfterException()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        Assert.Throws<InvalidOperationException>(
            () => context.Execute(() =>
            {
                throw new InvalidOperationException(
                    "Simulated construction failure.");
            }));

        Assert.Null(ConstructionExecutionContext.Current);
        Assert.Equal(0, context.RemainingPlans);
    }

    [Fact]
    public void NestedContextRestoresOuterContext()
    {
        var outer = new ConstructionExecutionContext(
            new[] { CreateApproval("player-1") });

        var inner = new ConstructionExecutionContext(
            new[] { CreateApproval("player-2") });

        outer.Execute(() =>
        {
            Assert.Same(
                outer,
                ConstructionExecutionContext.Current);

            inner.Execute(() =>
            {
                Assert.Same(
                    inner,
                    ConstructionExecutionContext.Current);

                Assert.Null(outer.TakeMatching(
                    "player-1", 2f, 1f, "24"));

                Assert.NotNull(inner.TakeMatching(
                    "player-2", 2f, 1f, "24"));
            });

            Assert.Same(
                outer,
                ConstructionExecutionContext.Current);

            Assert.NotNull(outer.TakeMatching(
                "player-1", 2f, 1f, "24"));
        });

        Assert.Null(ConstructionExecutionContext.Current);
    }

    [Fact]
    public void NestedExceptionRestoresOuterContext()
    {
        var outer = new ConstructionExecutionContext(
            new[] { CreateApproval("player-1") });

        var inner = new ConstructionExecutionContext(
            new[] { CreateApproval("player-2") });

        outer.Execute(() =>
        {
            Assert.Throws<InvalidOperationException>(() =>
                inner.Execute(() =>
                {
                    throw new InvalidOperationException(
                        "Simulated nested failure.");
                }));

            Assert.Same(
                outer,
                ConstructionExecutionContext.Current);

            Assert.NotNull(outer.TakeMatching(
                "player-1", 2f, 1f, "24"));
        });

        Assert.Null(ConstructionExecutionContext.Current);
    }

    [Fact]
    public void DeferredExecutionsRemainIsolated()
    {
        var firstApproval = CreateApproval("player-1");
        var secondApproval = CreateApproval("player-2");

        var first = new ConstructionExecutionContext(
            new[] { firstApproval });

        var second = new ConstructionExecutionContext(
            new[] { secondApproval });

        Action firstCast = () => first.Execute(() =>
        {
            Assert.Null(first.TakeMatching(
                "player-2", 2f, 1f, "24"));

            Assert.Same(
                firstApproval.Plan,
                first.TakeMatching(
                    "player-1", 2f, 1f, "24"));
        });

        Action secondCast = () => second.Execute(() =>
        {
            Assert.Null(second.TakeMatching(
                "player-1", 2f, 1f, "24"));

            Assert.Same(
                secondApproval.Plan,
                second.TakeMatching(
                    "player-2", 2f, 1f, "24"));
        });

        Assert.Null(ConstructionExecutionContext.Current);

        // Execute in reverse scheduling order.
        secondCast();

        Assert.Null(ConstructionExecutionContext.Current);
        Assert.Equal(1, first.RemainingPlans);

        firstCast();

        Assert.Null(ConstructionExecutionContext.Current);
        Assert.Equal(0, first.RemainingPlans);
        Assert.Equal(0, second.RemainingPlans);
    }

    [Fact]
    public void RejectedConstructionCannotBeApproved()
    {
        var approval = CreateApproval();

        var rejectedApproval = approval with
        {
            Plan = approval.Plan with
            {
                Allowed = false,
                RejectionReason = "Construction limit exceeded."
            }
        };

        Assert.Throws<ArgumentException>(() =>
            new ConstructionExecutionContext(
                new[] { rejectedApproval }));
    }

}

