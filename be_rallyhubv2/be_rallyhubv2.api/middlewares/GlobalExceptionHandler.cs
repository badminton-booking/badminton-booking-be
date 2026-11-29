using be_rallyhubv2.contract.abstractions.common;
using be_rallyhubv2.domain.exceptions;
using be_rallyhubv2.presentation.abstractions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace be_rallyhubv2.middlewares;
//lỗi nghiệp vụ là result rồi nên sẽ không đi qua bên này nữa
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment): IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ValidationException validation => ApiProblem.Validation(context, validation.Errors),
            DomainException domain => ApiProblem.Create(context, StatusCodes.Status400BadRequest, domain.Code),
            ConcurrencyConflictException => ApiProblem.FromError(context, CommonErrors.ConcurrencyConflict),
            BadHttpRequestException bad => ApiProblem.Create(context, bad.StatusCode, CommonErrors.BadRequest.Code),
            _ => Unexpected(context, exception)
        };
        
        context.Response.StatusCode = problem.Status!.Value;
        await context.Response.WriteAsJsonAsync(
            problem, options: null, contentType:  "application/problem+json", cancellationToken) ;
        
        return true;
    }

    private ProblemDetails Unexpected(HttpContext context, Exception exception)
    {
        logger.LogError(exception, "Unhandled exception for {Method} {Path}",
            context.Request.Method, context.Request.Path);
        
        var problem = ApiProblem.Create(context, StatusCodes.Status500InternalServerError, CommonErrors.Unexpected.Code);
        
        if(environment.IsDevelopment())
            problem.Extensions["exception"] = exception.ToString();
        
        return problem;
            
    }
}