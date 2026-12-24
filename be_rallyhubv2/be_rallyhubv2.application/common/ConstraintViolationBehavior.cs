using be_rallyhubv2.application.features.booking;
using be_rallyhubv2.application.features.favorites;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain;
using MediatR;

namespace be_rallyhubv2.application.common;

public sealed class ConstraintViolationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IBaseCommand
    where TResponse : Result

{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            return await next();
        }

        catch (ConstraintViolationException ex) when (ConstraintErrorMap.TryGet(ex.ConstraintName, out var error))
        {
            return ResultFactory.Failure<TResponse>(error);
        }
        catch (ConcurrencyConflictException)
        {
            return ResultFactory.Failure<TResponse>(CommonErrors.ConcurrencyConflict);
        }
    }
}

public class ConstraintErrorMap
{
    public static readonly IReadOnlyDictionary<string, Error> Errors = new Dictionary<string, Error>
    {
        ["ex_booking_details_court_time_overlap"] = BookingErrors.SlotTaken,
        ["ux_bookings_user_campaign_code"] = BookingErrors.CampaignCodeAlreadyUsed,
        ["ux_users_email"] = IdentityErrors.EmailTaken,
        ["ux_favorite_facilities_user_facility"] = FavoriteErrors.AlreadyExists,
    };

    public static bool TryGet(string constraintName, out Error error)
        => Errors.TryGetValue(constraintName, out error!);
}
