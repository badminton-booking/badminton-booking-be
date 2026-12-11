using System.Globalization;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.platform;

public sealed record UpdatePlatformConfigCommand(string Key, int? Value) : ICommand;

public sealed class UpdatePlatformConfigValidator : AbstractValidator<UpdatePlatformConfigCommand>
{
    public UpdatePlatformConfigValidator()
    {
        RuleFor(x => x.Value)
            .NotNull().WithErrorCode(PlatformErrors.ValueRequired.Code);
    }
}

public sealed class UpdatePlatformConfigHandler(IConfigRepository configs): ICommandHandler<UpdatePlatformConfigCommand>
{
    public async Task<Result> Handle(UpdatePlatformConfigCommand request, CancellationToken cancellationToken)
    {
        var notFound = PlatformErrors.ConfigNotFound with { Args = [request.Key] };

        if (!PlatformConfigRules.Ranges.TryGetValue(request.Key, out var range))
            return Result.Failure(notFound);
        
        var value = request.Value!.Value;
        
        if(value < range.Min || value > range.Max)
            return Result.Failure(PlatformErrors.ValueOutOfRange with  { Args = [range.Min, range.Max] });
        
        var config = await configs.GetPlatformByKeyAsync(request.Key, cancellationToken);
        if (config == null)
        {
            return Result.Failure(notFound);
        }

        config.Value = value.ToString(CultureInfo.InvariantCulture);
        return Result.Success();
    }
}