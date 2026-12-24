using System.Globalization;
using System.Reflection;
using System.Resources;
using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.favorite;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.application.features.platform;


namespace be_rallyhubv2.tests.unit.abstractions;

public class ErrorMessagesTests
{
    private static readonly ResourceManager Messages = new(typeof(ErrorMessages));

    public static IEnumerable<object[]> AllCodes() =>
        typeof(CommonErrors).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(Error))
            .Select(field => new object[] { ((Error)field.GetValue(null)!).Code })
            .Append(new object[] { "Common.NotFound" })
            .Concat(ConstraintErrorMap.Errors.Values.Select(x => new object[] { x.Code }))
            .Concat(typeof(FavoriteErrors).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field => new object[] { ((Error)field.GetValue(null)!).Code }))
            .Concat(typeof(IdentityErrors).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field => new object[] { ((Error)field.GetValue(null)!).Code }))
            .Concat(typeof(PlatformErrors).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field => new object[] { ((Error)field.GetValue(null)!).Code }))
            .DistinctBy(x => (string)x[0]);

    [Theory]
    [MemberData(nameof(AllCodes))]
    public void Every_code_has_english_and_vietnamese(string code)
    {
        var en = Messages.GetString(code, CultureInfo.InvariantCulture);
        var vi = Messages.GetString(code, new CultureInfo("vi"));

        Assert.False(string.IsNullOrWhiteSpace(en));
        Assert.False(string.IsNullOrWhiteSpace(vi));
        Assert.NotEqual(en, vi);
    }
}
