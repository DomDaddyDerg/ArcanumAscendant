
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressHeightApprovalTests
{
    private static FortressConstructionApproval CreateApproval(
        string? requestedHeight = "12")
    {
        var plan = new FortressConstructionPlan(
            true,
            24,
            12,
            FortressGeometry.CountBlocks(24, 12),
            250.0,
            1500.0);

        return new FortressConstructionApproval(
            "player-1",
            2f,
            1f,
            "24",
            plan,
            requestedHeight);
    }

    [Fact]
    public void MatchingHeightConsumesApproval()
    {
        var approval = CreateApproval();

        var context = new ConstructionExecutionContext(
            new[] { approval });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f, "24", "12");

            Assert.NotNull(plan);
            Assert.Equal(12, plan.Height);
            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData("3")]
    [InlineData("24")]
    [InlineData("32")]
    [InlineData(null)]
    [InlineData("")]
    public void DifferentHeightCannotConsumeApproval(
        string? requestedHeight)
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f, "24",
                requestedHeight);

            Assert.Null(plan);
            Assert.Equal(1, context.RemainingPlans);
        });
    }

    [Fact]
    public void AutomaticHeightRejectsExplicitHeight()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval(null) });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f, "24", "12");

            Assert.Null(plan);
            Assert.Equal(1, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void AutomaticHeightMatchesAbsentHeight(
        string? requestedHeight)
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval(null) });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f, "24",
                requestedHeight);

            Assert.NotNull(plan);
            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Fact]
    public void HeightMismatchPreservesValidApproval()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            var rejected = context.TakeMatching(
                "player-1", 2f, 1f, "24", "24");

            Assert.Null(rejected);
            Assert.Equal(1, context.RemainingPlans);

            var approved = context.TakeMatching(
                "player-1", 2f, 1f, "24", "12");

            Assert.NotNull(approved);
            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Fact]
    public void HeightApprovalCannotBeReused()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            Assert.NotNull(context.TakeMatching(
                "player-1", 2f, 1f, "24", "12"));

            Assert.Null(context.TakeMatching(
                "player-1", 2f, 1f, "24", "12"));
        });
    }

    [Fact]
    public void MatchingHeightDoesNotOverrideRadiusMismatch()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f, "12", "12");

            Assert.Null(plan);
            Assert.Equal(1, context.RemainingPlans);
        });
    }

    [Fact]
    public void DeferredHeightApprovalsRemainIsolated()
    {
        var firstApproval = CreateApproval("12");

        var secondApproval = firstApproval with
        {
            RequestedHeight = "24",
            Plan = firstApproval.Plan with
            {
                Height = 24,
                BlockCount =
                    FortressGeometry.CountBlocks(24, 24),
                RequiredManaCost = 3000.0
            }
        };

        var firstContext = new ConstructionExecutionContext(
            new[] { firstApproval });

        var secondContext = new ConstructionExecutionContext(
            new[] { secondApproval });

        secondContext.Execute(() =>
        {
            Assert.Null(secondContext.TakeMatching(
                "player-1", 2f, 1f, "24", "12"));

            var plan = secondContext.TakeMatching(
                "player-1", 2f, 1f, "24", "24");

            Assert.NotNull(plan);
            Assert.Equal(24, plan.Height);
        });

        firstContext.Execute(() =>
        {
            Assert.Null(firstContext.TakeMatching(
                "player-1", 2f, 1f, "24", "24"));

            var plan = firstContext.TakeMatching(
                "player-1", 2f, 1f, "24", "12");

            Assert.NotNull(plan);
            Assert.Equal(12, plan.Height);
        });

        Assert.Null(ConstructionExecutionContext.Current);
    }
}
