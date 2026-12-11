using be_rallyhubv2.domain;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.infrastructure.persistence;
using be_rallyhubv2.tests.integration.support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.persistence;

[Collection(PostgreSqlFixture.PostgreSqlCollection.Name)]
public class BookingOverlapTests(PostgreSqlFixture fixture)
{
    private const string Constraint = "ex_booking_details_court_time_overlap";
    private static readonly DateTimeOffset Start = BookingScenario.SevenPm;

    private async Task SaveAsync(BookingDetail detail)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Add(detail);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default);
    }

    [Theory]
    [InlineData(0)]   // trùng khít
    [InlineData(30)]  // đè nửa sau
    [InlineData(-30)] // đè nửa đầu
    public async Task Overlapping_time_on_the_same_court_is_rejected(int offsetMinutes)
    {
        var scenario = await BookingScenario.CreateAsync(fixture.Services);
        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start));

        var exception = await Assert.ThrowsAsync<ConstraintViolationException>(
            () => SaveAsync(scenario.NewDetail(scenario.CourtId, Start.AddMinutes(offsetMinutes))));

        Assert.Equal(ConstraintViolationKind.Exclusion, exception.Kind);
        Assert.Equal(Constraint, exception.ConstraintName);
    }

    [Fact]
    public async Task Back_to_back_slots_and_other_courts_are_allowed()
    {
        var scenario = await BookingScenario.CreateAsync(fixture.Services);
        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start));

        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start.AddHours(1)));
        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start.AddHours(-1)));
        await SaveAsync(scenario.NewDetail(scenario.OtherCourtId, Start));
    }

    [Theory]
    [InlineData(BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Expired)]
    public async Task Cancelled_or_expired_booking_frees_the_slot(BookingStatus status)
    {
        var scenario = await BookingScenario.CreateAsync(fixture.Services);
        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start, status: status));

        await SaveAsync(scenario.NewDetail(scenario.CourtId, Start));
    }

    // Nhiều người giành cùng một giờ, ghi thẳng: không bao giờ trùng, nhưng người thua
    // nhận một trong hai lỗi (trùng giờ, hoặc xung đột do deadlock).
    [Fact]
    public async Task Racing_writers_never_double_book()
    {
        var scenario = await BookingScenario.CreateAsync(fixture.Services);

        for (var round = 0; round < 3; round++)
        {
            var outcomes = await RaceAsync(scenario, Start.AddDays(round), lockCourtFirst: false);

            Assert.Single(outcomes, outcome => outcome == "booked");
            Assert.All(outcomes, outcome => Assert.Contains(outcome, new[] { "booked", "overlap", "conflict" }));
        }
    }

    // Khóa dòng sân trước khi ghi: mọi người thua đều nhận đúng lỗi trùng giờ.
    // Tính năng đặt sân PHẢI làm theo cách này.
    [Fact]
    public async Task Locking_the_court_first_gives_every_loser_the_overlap_error()
    {
        var scenario = await BookingScenario.CreateAsync(fixture.Services);

        for (var round = 0; round < 3; round++)
        {
            var outcomes = await RaceAsync(scenario, Start.AddDays(round), lockCourtFirst: true);

            Assert.Single(outcomes, outcome => outcome == "booked");
            Assert.Equal(7, outcomes.Count(outcome => outcome == "overlap"));
        }
    }

    private async Task<string[]> RaceAsync(BookingScenario scenario, DateTimeOffset start, bool lockCourtFirst)
    {
        var gate = new TaskCompletionSource();

        var contenders = Enumerable.Range(0, 8).Select(async _ =>
        {
            await using var scope = fixture.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            await gate.Task; // tất cả xuất phát cùng lúc

            await unitOfWork.BeginTransactionAsync(default);
            try
            {
                if (lockCourtFirst)
                    await db.Database.ExecuteSqlAsync(
                        $"SELECT 1 FROM courts WHERE id = {scenario.CourtId} FOR NO KEY UPDATE");

                db.Add(scenario.NewDetail(scenario.CourtId, start));
                await unitOfWork.SaveChangesAsync(default);
                await unitOfWork.CommitAsync(default);
                return "booked";
            }
            catch (ConstraintViolationException exception) when (exception.ConstraintName == Constraint)
            {
                await unitOfWork.RollbackAsync(default);
                return "overlap";
            }
            catch (ConcurrencyConflictException)
            {
                await unitOfWork.RollbackAsync(default);
                return "conflict";
            }
        }).ToArray();

        gate.SetResult();

        return await Task.WhenAll(contenders);
    }
}