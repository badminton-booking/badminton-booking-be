using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.infrastructure.persistence.configurations;

public static class EntityTypeBuilderExtensions
{
    public static IndexBuilder<TEntity> HasNamedIndex<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, object?>> columns, string name) where TEntity : class
        => builder.HasIndex(columns, name).HasDatabaseName(name);
    
    //case vấn đề:
    /*
     Nếu 2 unique index khác điều kiện nhưng cùng trên một cột,
     EF không tạo 2 index mà gộp thành 1 -> lần tạo sau ghi đề lên lần tạo trước đó, 
     và index lúc đầu bị biến mất mà không báo lỗi
     */
}

public static class IndexBuilderExtensions
{
    public static IndexBuilder<TEntity> WhenActive<TEntity>(this IndexBuilder<TEntity> index, string? condition = null)
        => index.HasFilter(BuilderFilter(condition));
    
    public static IndexBuilder<TEntity> UniqueWhenActive<TEntity>(this IndexBuilder<TEntity> index, string? condition = null)
    => index.IsUnique().HasFilter(BuilderFilter(condition));
        
    private static string BuilderFilter(string? condition)
    => string.IsNullOrWhiteSpace(condition)
        ? DbFilters.NotDeleted
        : $"{condition} AND {DbFilters.NotDeleted}";
}

public sealed class EnumStringConverter<TEnum> :ValueConverter<TEnum, String> where TEnum:  struct ,Enum
{
    public EnumStringConverter() 
        : base(value => EnumNaming<TEnum>.ToDb(value), text => EnumNaming<TEnum>.FromDb(text))
    {
        
    }
}

public static class EnumNaming<TEnum> where TEnum : struct ,Enum
{
    private static readonly Dictionary<TEnum, string> ToDbMap =
        Enum.GetValues<TEnum>().ToDictionary(x => x, x => ToUpperSnake(x.ToString()));
    
    private static readonly Dictionary<string, TEnum> FromDbMap =
        ToDbMap.ToDictionary(x => x.Value, x => x.Key);
    
    public static string ToDb(TEnum value) => ToDbMap[value];
    
    public static TEnum FromDb(string text) => FromDbMap[text];

    private static string ToUpperSnake(string name)
    {
        var builder = new System.Text.StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            var current = name[i];
            if (i > 0 && char.IsUpper(current) && !char.IsUpper(name[i - 1]))
            {
                builder.Append('_');
            }
            
            builder.Append(char.ToUpper(current));
        }
        
        return builder.ToString();
    }
}

// Cột timestamptz của Npgsql chỉ nhận offset 0. Đổi sang UTC ngay trước khi gửi xuống database.
public sealed class UtcDateTimeOffsetConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
{
    public UtcDateTimeOffsetConverter()
        : base(value => value.ToUniversalTime(), value => value)
    {
    }
}