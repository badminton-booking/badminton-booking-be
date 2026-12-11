using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.tests.integration.api;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.tests.integration.persistence;

public class UtcDateTimeOffsetTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    [Fact]
    public async Task Time_with_vietnam_offset_is_saved_and_queried_as_utc()
    {
        var user = await factory.AddUserAsync($"{Guid.NewGuid():N}@example.com", null, UserStatus.Verified);
        var expiresAt = new DateTimeOffset(2030, 1, 1, 7, 0, 0, TimeSpan.FromHours(7));

        var saved = await factory.QueryAsync(async db =>
        {
            db.Add(new RefreshToken
            {
                UserId = user.Id,
                TokenHash = new string('a', 64),
                FamilyId = Guid.NewGuid(),
                ExpiresAt = expiresAt
            });
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            // Tham số trong câu truy vấn cũng mang offset +07:00.
            return await db.Set<RefreshToken>()
                .SingleAsync(token => token.UserId == user.Id && token.ExpiresAt == expiresAt);
        });

        Assert.Equal(TimeSpan.Zero, saved.ExpiresAt.Offset);
        Assert.Equal(expiresAt.UtcDateTime, saved.ExpiresAt.UtcDateTime);
    }
}