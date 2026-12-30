using System;
using ArcanumAscendant.Infrastructure.Lifecycle;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class PatchOwnersTests
{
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