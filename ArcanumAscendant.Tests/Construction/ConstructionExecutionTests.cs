
using System;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class ConstructionExecutionTests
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



    private static FortressConstructionApproval CreateDimensionApproval(
        string radius,
        string? height,
        string? thickness)
    {
        int resolvedRadius = int.Parse(
            radius,
            System.Globalization.CultureInfo.InvariantCulture);

        int resolvedHeight = string.IsNullOrEmpty(height)
            ? 4
            : int.Parse(
                height,
                System.Globalization.CultureInfo.InvariantCulture);

        int resolvedThickness = string.IsNullOrEmpty(thickness)
            ? 1
            : int.Parse(
                thickness,
                System.Globalization.CultureInfo.InvariantCulture);

        int blockCount = FortressGeometry.CountBlocks(
            resolvedRadius,
            resolvedHeight,
            resolvedThickness);

        var plan = new FortressConstructionPlan(
            true,
            resolvedRadius,
            resolvedHeight,
            blockCount,
            250.0,
            Math.Max(250.0, 30.0 + blockCount * 0.5),
            null)
        {
            Thickness = resolvedThickness
        };

        return new FortressConstructionApproval(
            "player-1", 2f, 1f,
            radius, plan, height, thickness);
    }


    [Theory]
    [InlineData("24", "12", null, "12", null, 12, 1)]
    [InlineData("24", null, null, null, null, 4, 1)]
    [InlineData("24", null, null, "", null, 4, 1)]
    [InlineData("10", "12", "1", "12", "1", 12, 1)]
    [InlineData("10", "12", "2", "12", "2", 12, 2)]
    [InlineData("10", "12", "3", "12", "3", 12, 3)]
    [InlineData("10", "12", "5", "12", "5", 12, 5)]
    [InlineData("10", "12", null, "12", null, 12, 1)]
    [InlineData("10", "12", null, "12", "", 12, 1)]
    [InlineData("10", "12", "", "12", null, 12, 1)]
    [InlineData("10", "12", "", "12", "", 12, 1)]
    public void MatchingDimensionsConsumeApproval(
        string radius,
        string? approvedHeight,
        string? approvedThickness,
        string? requestedHeight,
        string? requestedThickness,
        int expectedHeight,
        int expectedThickness)
    {
        var approval = CreateDimensionApproval(
            radius, approvedHeight, approvedThickness);

        var context = new ConstructionExecutionContext(
            new[] { approval });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f,
                radius, requestedHeight,
                requestedThickness);

            Assert.NotNull(plan);
            Assert.Same(approval.Plan, plan);
            Assert.Equal(expectedHeight, plan.Height);
            Assert.Equal(expectedThickness, plan.Thickness);
            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData("24", "12", null, "3", null)]
    [InlineData("24", "12", null, "24", null)]
    [InlineData("24", "12", null, "32", null)]
    [InlineData("24", "12", null, null, null)]
    [InlineData("24", "12", null, "", null)]
    [InlineData("24", null, null, "12", null)]
    [InlineData("10", "12", "3", "12", "1")]
    [InlineData("10", "12", "3", "12", "2")]
    [InlineData("10", "12", "3", "12", "4")]
    [InlineData("10", "12", "3", "12", "5")]
    [InlineData("10", "12", "3", "12", null)]
    [InlineData("10", "12", "3", "12", "")]
    [InlineData("10", "12", null, "12", "1")]
    [InlineData("10", "12", null, "12", "3")]
    public void MismatchedDimensionsPreserveApproval(
        string radius,
        string? approvedHeight,
        string? approvedThickness,
        string? requestedHeight,
        string? requestedThickness)
    {
        var approval = CreateDimensionApproval(
            radius, approvedHeight, approvedThickness);

        var context = new ConstructionExecutionContext(
            new[] { approval });

        context.Execute(() =>
        {
            Assert.Null(context.TakeMatching(
                "player-1", 2f, 1f,
                radius, requestedHeight,
                requestedThickness));

            Assert.Equal(1, context.RemainingPlans);

            var plan = context.TakeMatching(
                "player-1", 2f, 1f,
                radius, approvedHeight,
                approvedThickness);

            Assert.Same(approval.Plan, plan);
            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData("24", "12", null)]
    [InlineData("10", "12", "3")]
    public void DimensionApprovalCannotBeReused(
        string radius,
        string height,
        string? thickness)
    {
        var approval = CreateDimensionApproval(
            radius, height, thickness);

        var context = new ConstructionExecutionContext(
            new[] { approval });

        context.Execute(() =>
        {
            Assert.Same(
                approval.Plan,
                context.TakeMatching(
                    "player-1", 2f, 1f,
                    radius, height, thickness));

            Assert.Null(context.TakeMatching(
                "player-1", 2f, 1f,
                radius, height, thickness));

            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData("24", null, "player-1", 2f, 1f, "12", "12")]
    [InlineData("10", "3", "player-2", 2f, 1f, "10", "12")]
    [InlineData("10", "3", "player-1", 3f, 1f, "10", "12")]
    [InlineData("10", "3", "player-1", 2f, 2f, "10", "12")]
    [InlineData("10", "3", "player-1", 2f, 1f, "12", "12")]
    [InlineData("10", "3", "player-1", 2f, 1f, "10", "8")]
    public void MatchingDimensionsDoNotOverrideOtherParameters(
        string approvedRadius,
        string? thickness,
        string playerUid,
        float level,
        float size,
        string requestedRadius,
        string requestedHeight)
    {
        var approval = CreateDimensionApproval(
            approvedRadius, "12", thickness);

        var context = new ConstructionExecutionContext(
            new[] { approval });

        context.Execute(() =>
        {
            Assert.Null(context.TakeMatching(
                playerUid, level, size,
                requestedRadius, requestedHeight,
                thickness));

            Assert.Equal(1, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData("24", "12", null, "24", null)]
    [InlineData("10", "12", "1", "12", "3")]
    public void DeferredDimensionApprovalsRemainIsolated(
        string radius,
        string firstHeight,
        string? firstThickness,
        string secondHeight,
        string? secondThickness)
    {
        var firstApproval = CreateDimensionApproval(
            radius, firstHeight, firstThickness);

        var secondApproval = CreateDimensionApproval(
            radius, secondHeight, secondThickness);

        var first = new ConstructionExecutionContext(
            new[] { firstApproval });

        var second = new ConstructionExecutionContext(
            new[] { secondApproval });

        second.Execute(() =>
        {
            Assert.Null(second.TakeMatching(
                "player-1", 2f, 1f,
                radius, firstHeight, firstThickness));

            Assert.Same(
                secondApproval.Plan,
                second.TakeMatching(
                    "player-1", 2f, 1f,
                    radius, secondHeight, secondThickness));

            Assert.Equal(0, second.RemainingPlans);
        });

        Assert.Null(ConstructionExecutionContext.Current);
        Assert.Equal(1, first.RemainingPlans);

        first.Execute(() =>
        {
            Assert.Null(first.TakeMatching(
                "player-1", 2f, 1f,
                radius, secondHeight, secondThickness));

            Assert.Same(
                firstApproval.Plan,
                first.TakeMatching(
                    "player-1", 2f, 1f,
                    radius, firstHeight, firstThickness));

            Assert.Equal(0, first.RemainingPlans);
        });

        Assert.Null(ConstructionExecutionContext.Current);
    }

    [Fact]
    public void ThicknessApprovalsPreserveQueueOrder()
    {
        var firstApproval = CreateDimensionApproval(
            "10", "12", "1");

        var secondApproval = CreateDimensionApproval(
            "10", "12", "3");

        var context = new ConstructionExecutionContext(
            new[] { firstApproval, secondApproval });

        context.Execute(() =>
        {
            Assert.Null(context.TakeMatching(
                "player-1", 2f, 1f, "10", "12", "3"));

            Assert.Equal(2, context.RemainingPlans);

            var first = context.TakeMatching(
                "player-1", 2f, 1f, "10", "12", "1");

            Assert.NotNull(first);
            Assert.Same(firstApproval.Plan, first);
            Assert.Equal(1, first.Thickness);

            var second = context.TakeMatching(
                "player-1", 2f, 1f, "10", "12", "3");

            Assert.NotNull(second);
            Assert.Same(secondApproval.Plan, second);
            Assert.Equal(3, second.Thickness);

            Assert.True(
                second.RequiredManaCost >
                first.RequiredManaCost);

            Assert.Equal(0, context.RemainingPlans);
        });
    }
}
