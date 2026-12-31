using BookingConcierge.Application.Common;

namespace BookingConcierge.Application.Tests;

public sealed class ConversationAccessTokenTests
{
    [Fact]
    public void Create_ReturnsUniqueHighEntropyTokens()
    {
        var first = ConversationAccessToken.Create();
        var second = ConversationAccessToken.Create();

        Assert.NotEqual(first, second);
        Assert.Equal(43, first.Length);
        Assert.DoesNotContain('=', first);
    }

    [Fact]
    public void Matches_AcceptsOnlyTheTokenThatProducedTheStoredHash()
    {
        var ownerToken = ConversationAccessToken.Create();
        var storedHash = ConversationAccessToken.Hash(ownerToken);

        Assert.True(ConversationAccessToken.Matches(ownerToken, storedHash));
        Assert.False(ConversationAccessToken.Matches(ConversationAccessToken.Create(), storedHash));
        Assert.False(ConversationAccessToken.Matches(null, storedHash));
        Assert.False(ConversationAccessToken.Matches(ownerToken, "invalid-hash"));
    }
}
