using be_rallyhubv2.domain;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.infrastructure.persistence;
using be_rallyhubv2.tests.integration.support;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.persistence;

// Luật nghiệp vụ: mỗi khách dùng mỗi mã giảm giá đúng 1 lần.
[Collection(PostgreSqlFixture.PostgreSqlCollection.Name)]
public class CampaignCodeUsageTests(PostgreSqlFixture fixture)
{
    private static readonly DateTimeOffset Start = BookingScenario.SevenPm;

    private async Task SaveAsync(BookingDetail detail)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Add(detail);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default);
    }

    [Theory]
    [InlineData(BookingStatus.PendingPayment)]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Completed)]
    public async Task The_same_customer_cannot_use_a_code_twice(BookingStatus firstStatus)
    {
        var scenario = await BookingScenario.CreateAsync(fixture.Services);
        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start, useCampaignCode: true, status: firstStatus));

        var exception = await Assert.ThrowsAsync<ConstraintViolationException>(
            () => SaveAsync(scenario.NewDetail(scenario.CourtId, Start.AddDays(1), useCampaignCode: true)));

        Assert.Equal(ConstraintViolationKind.Unique, exception.Kind);
        Assert.Equal("ux_bookings_user_campaign_code", exception.ConstraintName);
    }

    [Theory]
    [InlineData(BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Expired)]
    public async Task The_code_can_be_reused_after_cancel_or_expiry(BookingStatus firstStatus)
    {
        var scenario = await BookingScenario.CreateAsync(fixture.Services);
        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start, useCampaignCode: true, status: firstStatus));

        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start.AddDays(1), useCampaignCode: true));
    }

    [Fact]
    public async Task Another_customer_can_use_the_same_code()
    {
        var scenario = await BookingScenario.CreateAsync(fixture.Services);
        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start, useCampaignCode: true));

        await SaveAsync(scenario.NewDetail(
            scenario.CourtId, Start.AddDays(1), scenario.OtherCustomerId, useCampaignCode: true));
    }
}