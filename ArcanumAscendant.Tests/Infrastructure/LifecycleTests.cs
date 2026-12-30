using ArcanumAscendant.Infrastructure.Lifecycle;
using System.Collections.Generic;
using System;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class LifecycleTests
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

    [Fact]
    public void NewCollectionHasNoOwners()
    {
        var owners = new PatchOwners();

        Assert.Equal(0, owners.Count);
    }

    [Fact]
    public void AddRegistersOwner()
    {
        var owners = new PatchOwners();
        var owner = new object();

        Assert.True(owners.Add(owner));
        Assert.True(owners.Contains(owner));
        Assert.Equal(1, owners.Count);
    }

    [Fact]
    public void DuplicateOwnerIsNotRegisteredTwice()
    {
        var owners = new PatchOwners();
        var owner = new object();

        Assert.True(owners.Add(owner));
        Assert.False(owners.Add(owner));
        Assert.Equal(1, owners.Count);
    }

    [Fact]
    public void DistinctOwnersAreRegisteredIndependently()
    {
        var owners = new PatchOwners();

        Assert.True(owners.Add(new object()));
        Assert.True(owners.Add(new object()));

        Assert.Equal(2, owners.Count);
    }

    [Fact]
    public void OwnershipUsesReferenceEquality()
    {
        var owners = new PatchOwners();

        var first = new EquivalentOwner(1);
        var second = new EquivalentOwner(1);

        Assert.Equal(first, second);
        Assert.NotSame(first, second);

        Assert.True(owners.Add(first));
        Assert.False(owners.Contains(second));

        Assert.True(owners.Add(second));
        Assert.Equal(2, owners.Count);
    }

    [Fact]
    public void RemovingOwnerPreservesOtherOwners()
    {
        var owners = new PatchOwners();

        var first = new object();
        var second = new object();

        owners.Add(first);
        owners.Add(second);

        Assert.True(owners.Remove(first));

        Assert.False(owners.Contains(first));
        Assert.True(owners.Contains(second));
        Assert.Equal(1, owners.Count);
    }

    [Fact]
    public void UnknownOwnerCannotRemoveExistingOwner()
    {
        var owners = new PatchOwners();
        var owner = new object();

        owners.Add(owner);

        Assert.False(owners.Remove(new object()));

        Assert.True(owners.Contains(owner));
        Assert.Equal(1, owners.Count);
    }

    [Fact]
    public void RepeatedRemovalIsHarmless()
    {
        var owners = new PatchOwners();
        var owner = new object();

        owners.Add(owner);

        Assert.True(owners.Remove(owner));
        Assert.False(owners.Remove(owner));

        Assert.Equal(0, owners.Count);
    }

    [Fact]
    public void RemovedOwnerCanBeRegisteredAgain()
    {
        var owners = new PatchOwners();
        var owner = new object();

        owners.Add(owner);
        owners.Remove(owner);

        Assert.True(owners.Add(owner));
        Assert.True(owners.Contains(owner));
    }

    [Fact]
    public void ClearRemovesAllOwners()
    {
        var owners = new PatchOwners();

        var first = new object();
        var second = new object();

        owners.Add(first);
        owners.Add(second);

        owners.Clear();

        Assert.Equal(0, owners.Count);
        Assert.False(owners.Contains(first));
        Assert.False(owners.Contains(second));
    }

    [Fact]
    public void AddRejectsNullOwner()
    {
        var owners = new PatchOwners();

        Assert.Throws<ArgumentNullException>(
            () => owners.Add(null!));
    }

    [Fact]
    public void ContainsRejectsNullOwner()
    {
        var owners = new PatchOwners();

        Assert.Throws<ArgumentNullException>(
            () => owners.Contains(null!));
    }

    [Fact]
    public void RemoveRejectsNullOwner()
    {
        var owners = new PatchOwners();

        Assert.Throws<ArgumentNullException>(
            () => owners.Remove(null!));
    }

    private sealed record EquivalentOwner(int Value);
}
