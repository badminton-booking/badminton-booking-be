using System.Text.Json.Serialization;

namespace be_rallyhubv2.application.common;

public class Result
{
    //chỉ có lớp con mới được gọi constructor đó, code bên ngoài thì không
    protected Result(bool isSuccess, IReadOnlyList<Error> errors)
    {
        if (isSuccess && errors.Count > 0)
        {
            throw new InvalidOperationException("A successful result cannot contain errors.");
        }

        if (!isSuccess && errors.Count == 0)
        {
            throw new InvalidOperationException("A failed result must contain at least one error.");
        }
        
        IsSuccess = isSuccess;
        Errors = errors;
    }
    public bool IsSuccess  { get; }
    public bool IsFailure => !IsSuccess;
    public IReadOnlyList<Error> Errors { get; }
    
    public static Result Success() => new(true, Array.Empty<Error>()); 
    public static Result Failure(params Error[] errors) => new (false, errors);

}

public sealed class Result<T>: Result
{
    private readonly T? _value;
    
    [JsonConstructor]
    //kêu thằng jsonConstructor này dựng cái constructor private này thành object
    //mình chỉ cache những kết quả thành công thôi, nên thường list errors sẽ empty
    private Result(T? value, bool isSuccess, IReadOnlyList<Error> errors) : base(isSuccess, errors)
    {
        _value = value;
    }
    
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("The value of a failed result cannot be accessed. ");

    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(value, true, Array.Empty<Error>());
    }
    
    public new static Result<T> Failure(params Error[] errors) => new(default, false, errors);
    
    //return Result<BookingResponse>.Failure(BookingErrors.SlotTaken);   // thất bại
    //return Result<BookingResponse>.Success(response); 
}

//định nghĩa một lỗi gồm mã, lỗi và tham số
public sealed record class Error(string Code, ErrorType Type, params object[] Args)
{
    public static Error Failure(string code, params object[] args) => new(code, ErrorType.Failure, args);
    public static Error Validation(string code, params object[] args) => new(code, ErrorType.Validation, args);
    public static Error NotFound(string code, params object[] args) => new(code, ErrorType.NotFound, args);
    public static Error Conflict(string code, params object[] args) => new(code, ErrorType.Conflict, args);
    public static Error Unauthorized(string code, params object[] args) => new(code, ErrorType.Unauthorized, args);
    public static Error Forbidden(string code, params object[] args) => new(code, ErrorType.Forbidden, args);
}

public enum ErrorType
{
    Failure,
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden
}

public static class CommonErrors
{
    public static readonly Error ValidationFailed = Error.Validation("Validation.Failed");
    public static readonly Error Unauthorized = Error.Unauthorized("Auth.Unauthorized");
    public static readonly Error Forbidden = Error.Forbidden("Auth.Forbidden");
    public static readonly Error ConcurrencyConflict = Error.Conflict("Common.ConcurrencyConflict");
    public static readonly Error Unexpected = Error.Failure("Common.Unexpected");
    public static readonly Error RateLimited = Error.Failure("Common.RateLimited");
    public static readonly Error OriginNotAllowed = Error.Forbidden("Common.OriginNotAllowed");
    public static readonly Error RouteNotFound = Error.NotFound("Common.RouteNotFound");
    public static readonly Error BadRequest = Error.Failure("Common.BadRequest");
    public static readonly Error InvalidAmount = Error.Validation("Common.InvalidAmount");


    public static Error NotFound(string resource) => Error.NotFound("Common.NotFound", resource);
    public static Error Conflict() => Error.Conflict("Common.Conflict");
}
