using System;
using System.Collections.Generic;
using ArcanumAscendant.Infrastructure.Lifecycle;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class CleanupScopeTests
{
    [Fact]
    public void EmptyScopeCanBeDisposed()
    {
        var scope = new CleanupScope();

        scope.Dispose();
        scope.Dispose();
    }

    [Fact]
    public void CleanupRunsInReverseRegistrationOrder()
    {
        var scope = new CleanupScope();
        var calls = new List<int>();

        scope.Add(() => calls.Add(1));
        scope.Add(() => calls.Add(2));
        scope.Add(() => calls.Add(3));

        scope.Dispose();

        Assert.Equal(
            new[] { 3, 2, 1 },
            calls);
    }

    [Fact]
    public void SuccessfulCleanupRunsOnlyOnce()
    {
        var scope = new CleanupScope();
        int calls = 0;

        scope.Add(() => calls++);

        scope.Dispose();
        scope.Dispose();

        Assert.Equal(1, calls);
    }

    [Fact]
    public void NullCleanupIsRejected()
    {
        var scope = new CleanupScope();

        Assert.Throws<ArgumentNullException>(
            () => scope.Add(null!));
    }

    [Fact]
    public void CannotRegisterAfterDisposal()
    {
        var scope = new CleanupScope();

        scope.Dispose();

        Assert.Throws<ObjectDisposedException>(
            () => scope.Add(() => { }));
    }

    [Fact]
    public void CleanupContinuesAfterFailure()
    {
        var scope = new CleanupScope();
        var calls = new List<int>();

        scope.Add(() => calls.Add(1));

        scope.Add(() =>
        {
            calls.Add(2);

            throw new InvalidOperationException(
                "Cleanup failed.");
        });

        scope.Add(() => calls.Add(3));

        Assert.Throws<AggregateException>(
            () => scope.Dispose());

        Assert.Equal(
            new[] { 3, 2, 1 },
            calls);
    }

    [Fact]
    public void MultipleFailuresAreAggregated()
    {
        var scope = new CleanupScope();

        var first = new InvalidOperationException(
            "First failure.");

        var second = new ArgumentException(
            "Second failure.");

        scope.Add(() => throw first);
        scope.Add(() => throw second);

        var error = Assert.Throws<AggregateException>(
            () => scope.Dispose());

        Assert.Equal(2, error.InnerExceptions.Count);

        Assert.Same(second, error.InnerExceptions[0]);
        Assert.Same(first, error.InnerExceptions[1]);
    }

    [Fact]
    public void FailedCleanupCanBeRetried()
    {
        var scope = new CleanupScope();
        int attempts = 0;

        scope.Add(() =>
        {
            attempts++;

            if (attempts == 1)
            {
                throw new InvalidOperationException(
                    "Temporary failure.");
            }
        });

        Assert.Throws<AggregateException>(
            () => scope.Dispose());

        scope.Dispose();

        Assert.Equal(2, attempts);
    }

    [Fact]
    public void RetryDoesNotRepeatSuccessfulOperations()
    {
        var scope = new CleanupScope();

        int successfulCalls = 0;
        int failedCalls = 0;

        scope.Add(() => successfulCalls++);

        scope.Add(() =>
        {
            failedCalls++;

            if (failedCalls == 1)
            {
                throw new InvalidOperationException(
                    "Temporary failure.");
            }
        });

        Assert.Throws<AggregateException>(
            () => scope.Dispose());

        scope.Dispose();
        scope.Dispose();

        Assert.Equal(1, successfulCalls);
        Assert.Equal(2, failedCalls);
    }

    [Fact]
    public void FailedOperationsRetainTheirExecutionOrder()
    {
        var scope = new CleanupScope();

        var calls = new List<int>();
        bool shouldFail = true;

        scope.Add(() =>
        {
            calls.Add(1);

            if (shouldFail)
            {
                throw new InvalidOperationException();
            }
        });

        scope.Add(() => calls.Add(2));

        scope.Add(() =>
        {
            calls.Add(3);

            if (shouldFail)
            {
                throw new InvalidOperationException();
            }
        });

        Assert.Throws<AggregateException>(
            () => scope.Dispose());

        shouldFail = false;

        scope.Dispose();

        Assert.Equal(
            new[] { 3, 2, 1, 3, 1 },
            calls);
    }

    [Fact]
    public void PersistentFailureRemainsRetryable()
    {
        var scope = new CleanupScope();
        int attempts = 0;

        scope.Add(() =>
        {
            attempts++;

            throw new InvalidOperationException();
        });

        Assert.Throws<AggregateException>(
            () => scope.Dispose());

        Assert.Throws<AggregateException>(
            () => scope.Dispose());

        Assert.Equal(2, attempts);
    }

    [Fact]
    public void FailedDisposalStillPreventsRegistration()
    {
        var scope = new CleanupScope();

        scope.Add(() =>
            throw new InvalidOperationException());

        Assert.Throws<AggregateException>(
            () => scope.Dispose());

        Assert.Throws<ObjectDisposedException>(
            () => scope.Add(() => { }));
    }

    [Fact]
    public void ReentrantDisposalIsRejected()
    {
        var scope = new CleanupScope();
        bool rejected = false;

        scope.Add(() =>
        {
            Assert.Throws<InvalidOperationException>(
                () => scope.Dispose());

            rejected = true;
        });

        scope.Dispose();

        Assert.True(rejected);
    }

    [Fact]
    public void RegistrationDuringCleanupIsRejected()
    {
        var scope = new CleanupScope();
        bool rejected = false;

        scope.Add(() =>
        {
            Assert.Throws<ObjectDisposedException>(
                () => scope.Add(() => { }));

            rejected = true;
        });

        scope.Dispose();

        Assert.True(rejected);
    }
}