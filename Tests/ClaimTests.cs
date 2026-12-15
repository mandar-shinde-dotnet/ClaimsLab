
using Domain;
using Xunit;

namespace Tests;

public class ClaimTests
{
    [Fact]
    public void NewClaim_ShouldHavePendingStatus()
    {
        // Arrange
        var claim = new Claim();

        // Assert
        Assert.Equal("Pending", claim.Status);
    }

    [Fact]
    public void PendingClaim_ShouldBeApproved()
    {
        // Arrange
        var claim = new Claim();

        // Act
        var result = claim.Decide(true);

        // Assert
        Assert.True(result);
        Assert.Equal("Approved", claim.Status);
    }

    [Fact]
    public void PendingClaim_ShouldBeRejected()
    {
        // Arrange
        var claim = new Claim();

        // Act
        var result = claim.Decide(false);

        // Assert
        Assert.True(result);
        Assert.Equal("Rejected", claim.Status);
    }

    [Fact]
    public void ApprovedClaim_ShouldNotBeRejected()
    {
        // Arrange
        var claim = new Claim();
        claim.Decide(true);

        // Act
        var result = claim.Decide(false);

        // Assert
        Assert.False(result);
        Assert.Equal("Approved", claim.Status);
    }

    [Fact]
    public void RejectedClaim_ShouldNotBeApproved()
    {
        // Arrange
        var claim = new Claim();
        claim.Decide(false);

        // Act
        var result = claim.Decide(true);

        // Assert
        Assert.False(result);
        Assert.Equal("Rejected", claim.Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SuccessfulDecision_ShouldChangeVersion(bool approve)
    {
        // Arrange
        var claim = new Claim();
        var originalVersion = claim.Version;

        // Act
        claim.Decide(approve);

        // Assert
        Assert.NotEqual(originalVersion, claim.Version);
    }

    [Fact]
    public void FailedDecision_ShouldNotChangeVersion()
    {
        // Arrange
        var claim = new Claim();
        claim.Decide(true);

        var originalVersion = claim.Version;

        // Act
        claim.Decide(false);

        // Assert
        Assert.Equal(originalVersion, claim.Version);
    }
}