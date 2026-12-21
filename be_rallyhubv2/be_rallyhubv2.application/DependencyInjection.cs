using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace be_rallyhubv2.application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection service)//interface đại diện cho tập hợp các thông tin đăng ký service trong ASP.NET
    {
        //đăng ký FluentValidation
        service.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);//dùng việc scanning assembly giúp tự động hóa việc đăng ký thủ công validator cho từng cái

        //đăng ksy MidiatR
        //       đăng ký các thành phần cần thiết cho MidiatR
        service.AddMediatR(config =>
        {
            config.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
// tìm kiếm và đăng ký các Handler phù hợp trong Assembly
//Khi khởi tạo ứng dụng - MidiatR này nó quét qua Application Assembly và đăng ký các Handler theo những interface mà MediatR hỗ trợ
            //pipeline behavior
            config.AddOpenBehavior(typeof(LoggingBehavior<,>));//ghi lại log quá trình xử lý
            config.AddOpenBehavior(typeof(ValidationBehavior<,>));//chạy validator trwuocs khi xử lý nghiệp vụ
            config.AddOpenBehavior(typeof(CachingBehavior<,>));//quản lý cache cho những Request phù hợp
            config.AddOpenBehavior(typeof(ConstraintViolationBehavior<,>));//xử lý lỗi ràng buộc database
            config.AddOpenBehavior(typeof(TransactionBehavior<,>));//quản lý transaction cho những request cần ghi dữ liệu
        });
//cách viết typeof(LoggingBehavior<,>) => open generic type
        service.TryAddSingleton(TimeProvider.System);//chỉ đăng ksy nếu chưa có registration cho service type tương ứng
        service.AddScoped<IPostCommitActionQueue, PostCommitActionQueue>();
        service.AddScoped<IPermissionService, PermissionService>();
        service.AddScoped<SessionIssuer>();


        return service;
    }
}