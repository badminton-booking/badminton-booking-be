using System.Diagnostics.CodeAnalysis;
using be_rallyhubv2.domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace be_rallyhubv2.infrastructure.persistence;

internal static class PostgresErrorTranslator
{
    public static bool TryTranslate(
        DbUpdateException exception, [NotNullWhen(true)] out ConstraintViolationException? translated)
    {
        
        translated = null;

        if (exception.InnerException is not PostgresException postgres || postgres.ConstraintName is null)
            return false;

        ConstraintViolationKind? kind = postgres.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => ConstraintViolationKind.Unique,
            PostgresErrorCodes.ExclusionViolation => ConstraintViolationKind.Exclusion,
            PostgresErrorCodes.CheckViolation => ConstraintViolationKind.Check,
            PostgresErrorCodes.ForeignKeyViolation => ConstraintViolationKind.ForeignKey,
            _ => null
        };

        if (kind is null)
            return false;
        
        translated = new ConstraintViolationException(kind.Value, postgres.ConstraintName, exception);
        return true;
    }
    
    // Deadlock / serialization failure: database hủy một bên để bên kia đi tiếp. Không phải lỗi dữ liệu.
    // EF bọc lỗi này trong nhiều lớp exception nên phải dò theo InnerException.
    public static bool IsConcurrencyConflict(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException
                {
                    SqlState: PostgresErrorCodes.DeadlockDetected or PostgresErrorCodes.SerializationFailure
                })
                return true;
        }

        return false;
    }
}