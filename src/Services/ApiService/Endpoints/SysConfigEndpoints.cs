using IAMMod.Managers;
using IAMMod.Models.SysConfigDtos;

namespace ApiService.Endpoints;

public sealed class SysConfigEndpoints : RestEndpointBase
{
    public static void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = MapGroup(endpoints, "/api/SysConfig", "SysConfig", WebConst.AdminUser);
        group.MapGet("/public/website", GetBranding).AllowAnonymous().WithName("SysConfig_GetBranding");
        group.MapGet("/{category}", GetByCategory).WithName("SysConfig_GetByCategory");
        group.MapPut("/website", UpdateWebsite).WithName("SysConfig_UpdateWebsite");
    }

    /// <summary>读取登录页面公开展示的企业名称和 Logo。</summary>
    public static Task<WebsiteSettingsDto> GetBranding(SysConfigManager manager, CancellationToken cancellationToken)
        => manager.GetWebsiteAsync(cancellationToken);

    /// <summary>读取指定类别的站点配置。</summary>
    public static async Task<ApiResult<WebsiteSettingsDto>> GetByCategory(
        string category, SysConfigManager manager, CancellationToken cancellationToken)
        => category == SysConfigManager.Website ? await manager.GetWebsiteAsync(cancellationToken) : NotFound();

    /// <summary>更新网站的企业名称和 Logo 地址。</summary>
    public static async Task<ApiResult<WebsiteSettingsDto>> UpdateWebsite(
        WebsiteSettingsDto data, SysConfigManager manager, CancellationToken cancellationToken)
    {
        if (!SysConfigManager.IsValid(data)) return BadRequest(Localizer.Message(Localizer.InvalidWebsiteSettings));
        var result = await manager.SaveWebsiteAsync(data, cancellationToken);
        return result is null ? NotFound() : result;
    }
}
