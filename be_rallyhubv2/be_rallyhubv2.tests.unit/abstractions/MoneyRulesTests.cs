using be_rallyhubv2.application.common;
using FluentValidation;

namespace be_rallyhubv2.tests.unit.abstractions;

public class MoneyRulesTests
{
    private sealed record Payment(long Amount);

    private sealed class PaymentValidator : AbstractValidator<Payment>
    {
        public PaymentValidator() => RuleFor(x => x.Amount).VndAmount();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(150_000, true)]
    [InlineData(-1, false)]
    public void Amount_must_not_be_negative(long amount, bool valid)
    {
        var result = new PaymentValidator().Validate(new Payment(amount));

        Assert.Equal(valid, result.IsValid);
        Assert.All(result.Errors, error => Assert.Equal("Common.InvalidAmount", error.ErrorCode));
    }
}