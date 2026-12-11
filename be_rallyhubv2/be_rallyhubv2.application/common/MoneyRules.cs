using FluentValidation;

namespace be_rallyhubv2.application.common;
//rule dùng chung nên đặt ở đây
public static class MoneyRules
{
    // Tiền là số nguyên VND (long): không có số lẻ, không được âm.
    public static IRuleBuilderOptions<T, long> VndAmount<T>(this IRuleBuilder<T, long> rule)
        => rule
            .GreaterThanOrEqualTo(0)
            .WithErrorCode(CommonErrors.InvalidAmount.Code);
}