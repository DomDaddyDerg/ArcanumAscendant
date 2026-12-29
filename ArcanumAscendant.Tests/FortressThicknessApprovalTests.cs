
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressThicknessApprovalTests
{
    private static FortressConstructionApproval CreateApproval(
        string? requestedThickness = "3")
    {
        var plan = FortressConstructionPlanner.Create(
            2f,
            1f,
            "10",
            250.0,
            new ConstructionConfig(),
            "12",
            requestedThickness);

        Assert.True(plan.Allowed);

        return new FortressConstructionApproval(
            "player-1",
            2f,
            1f,
            "10",
            plan,
            "12",
            requestedThickness);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("2", 2)]
    [InlineData("3", 3)]
    [InlineData("5", 5)]
    public void MatchingThicknessConsumesApproval(
        string requestedThickness,
        int expected)
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval(requestedThickness) });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", requestedThickness);

            Assert.NotNull(plan);
            Assert.Equal(expected, plan.Thickness);
            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("4")]
    [InlineData("5")]
    [InlineData(null)]
    [InlineData("")]
    public void DifferentThicknessCannotConsumeApproval(
        string? requestedThickness)
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", requestedThickness);

            Assert.Null(plan);
            Assert.Equal(1, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData("1")]
    [InlineData("3")]
    public void AutomaticThicknessRejectsExplicitThickness(
        string requestedThickness)
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval(null) });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", requestedThickness);

            Assert.Null(plan);
            Assert.Equal(1, context.RemainingPlans);
        });
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "")]
    [InlineData("", null)]
    [InlineData("", "")]
    public void UnspecifiedThicknessMatchesAbsentThickness(
        string? approvedThickness,
        string? requestedThickness)
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval(approvedThickness) });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", requestedThickness);

            Assert.NotNull(plan);
            Assert.Equal(1, plan.Thickness);
            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Fact]
    public void ThicknessMismatchPreservesValidApproval()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            Assert.Null(context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "5"));

            Assert.Equal(1, context.RemainingPlans);

            var plan = context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "3");

            Assert.NotNull(plan);
            Assert.Equal(3, plan.Thickness);
            Assert.Equal(0, context.RemainingPlans);
        });
    }

    [Fact]
    public void ThicknessApprovalCannotBeReused()
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            Assert.NotNull(context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "3"));

            Assert.Null(context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "3"));
        });
    }

    [Theory]
    [InlineData("player-2", 2f, 1f, "10", "12")]
    [InlineData("player-1", 3f, 1f, "10", "12")]
    [InlineData("player-1", 2f, 2f, "10", "12")]
    [InlineData("player-1", 2f, 1f, "12", "12")]
    [InlineData("player-1", 2f, 1f, "10", "8")]
    public void MatchingThicknessDoesNotOverrideOtherParameters(
        string playerUid,
        float level,
        float size,
        string radius,
        string height)
    {
        var context = new ConstructionExecutionContext(
            new[] { CreateApproval() });

        context.Execute(() =>
        {
            var plan = context.TakeMatching(
                playerUid,
                level,
                size,
                radius,
                height,
                "3");

            Assert.Null(plan);
            Assert.Equal(1, context.RemainingPlans);
        });
    }

    [Fact]
    public void DeferredThicknessApprovalsRemainIsolated()
    {
        var firstContext = new ConstructionExecutionContext(
            new[] { CreateApproval("1") });

        var secondContext = new ConstructionExecutionContext(
            new[] { CreateApproval("3") });

        secondContext.Execute(() =>
        {
            Assert.Null(secondContext.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "1"));

            var plan = secondContext.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "3");

            Assert.NotNull(plan);
            Assert.Equal(3, plan.Thickness);
            Assert.Equal(0, secondContext.RemainingPlans);
        });

        firstContext.Execute(() =>
        {
            Assert.Null(firstContext.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "3"));

            var plan = firstContext.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "1");

            Assert.NotNull(plan);
            Assert.Equal(1, plan.Thickness);
            Assert.Equal(0, firstContext.RemainingPlans);
        });

        Assert.Null(ConstructionExecutionContext.Current);
    }

    [Fact]
    public void ThicknessApprovalsPreserveQueueOrder()
    {
        var context = new ConstructionExecutionContext(
            new[]
            {
                CreateApproval("1"),
                CreateApproval("3")
            });

        context.Execute(() =>
        {
            Assert.Null(context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "3"));

            Assert.Equal(2, context.RemainingPlans);

            var first = context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "1");

            Assert.NotNull(first);
            Assert.Equal(1, first.Thickness);

            var second = context.TakeMatching(
                "player-1", 2f, 1f,
                "10", "12", "3");

            Assert.NotNull(second);
            Assert.Equal(3, second.Thickness);

            Assert.True(
                second.RequiredManaCost >
                first.RequiredManaCost);

            Assert.Equal(0, context.RemainingPlans);
        });
    }
}
