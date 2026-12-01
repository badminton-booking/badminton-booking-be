namespace be_rallyhubv2.domain.abstractions.repositories;

public interface IPermissionRepository
{
    Task<IReadOnlyList<string>> GetCodeByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    
    Task<IReadOnlyList<string>> GetCodeByRoleIdAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken cancellationToken);
    //dùng cho user vừa đăng ký qua Google, vì lúc đó họ chưa được lưu xuống Db nên không tra theo userId được
}