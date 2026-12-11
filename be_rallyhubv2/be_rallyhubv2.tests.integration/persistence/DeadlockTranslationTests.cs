using be_rallyhubv2.domain;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.infrastructure.persistence;
using be_rallyhubv2.tests.integration.support;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace be_rallyhubv2.tests.integration.persistence;

[Collection(PostgreSqlFixture.PostgreSqlCollection.Name)]
public class DeadlockTranslationTests(PostgreSqlFixture fixture)
{
    // Hai transaction sửa hai dòng theo thứ tự NGƯỢC nhau: PostgreSQL chắc chắn phát hiện deadlock.
    [Fact]
    public async Task Deadlock_is_translated_to_a_concurrency_conflict()
    {
        var scenario = await BookingScenario.CreateAsync(fixture.Services);

        await using var first = fixture.Services.CreateAsyncScope();
        await using var second = fixture.Services.CreateAsyncScope();

        // Bước 1: mỗi bên khóa một sân.
        await BeginAndRenameAsync(first.ServiceProvider, scenario.CourtId);
        await BeginAndRenameAsync(second.ServiceProvider, scenario.OtherCourtId);

        // Bước 2: mỗi bên đòi sân bên kia đang giữ.
        var results = await Task.WhenAll(
            RenameAndCommitAsync(first.ServiceProvider, scenario.OtherCourtId),
            RenameAndCommitAsync(second.ServiceProvider, scenario.CourtId));

        // Đúng một bên bị chọn làm "nạn nhân", bên còn lại đi tiếp.
        Assert.Single(results, succeeded => succeeded);
        Assert.Single(results, succeeded => !succeeded);
    }
    
    // //vì mình chưa bắt lỗi 40P1-> nên test trên lúc chưa bổ sung deadlock sẽ bị lỗi
    // //Deadlock/ serrialization failure: database hủy một bên đẻ bên kia đi tiếp. Không phải lỗi dữ liệu
    // public static bool IsConcurrencyConflict(Exception exception)
    // {
    //     for (Exception? current = exception; current != null; current = current.InnerException)
    //     {
    //         if(current is PostgresException{ SqlState: PostgresErrorCodes.DeadlockDetected or PostgresErrorCodes.SerializationFailure})
    //             return true;
    //     } 
    //     return false;
    // }

    private static async Task BeginAndRenameAsync(IServiceProvider services, Guid courtId)
    {
        await services.GetRequiredService<IUnitOfWork>().BeginTransactionAsync(default);
        await RenameAsync(services, courtId);
    }

    private static async Task<bool> RenameAndCommitAsync(IServiceProvider services, Guid courtId)
    {
        var unitOfWork = services.GetRequiredService<IUnitOfWork>();

        try
        {
            await RenameAsync(services, courtId);
            await unitOfWork.CommitAsync(default);
            return true;
        }
        catch (ConcurrencyConflictException)
        {
            await unitOfWork.RollbackAsync(default); // nhả khóa để bên kia chạy tiếp
            return false;
        }
    }

    private static async Task RenameAsync(IServiceProvider services, Guid courtId)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var court = await db.FindAsync<Court>(courtId);
        court!.Name = Guid.NewGuid().ToString("N");

        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(default);
    }
}
/*

Transaction A (first)            Transaction B (second)                
  Bước 1   UPDATE sân 1 → khóa sân 1        UPDATE sân 2 → khóa sân 2             
  Bước 2   UPDATE sân 2 → chờ B nhả ⏳       UPDATE sân 1 → chờ A nhả ⏳          
                       ↖──────── vòng tròn ────────↗                              
           PostgreSQL thấy vòng chờ (sau ~1 giây) → hủy 1 bên, lỗi 40P01          
           Bên bị hủy: rollback, nhả khóa → bên kia chạy tiếp, commit OK 
           
 */