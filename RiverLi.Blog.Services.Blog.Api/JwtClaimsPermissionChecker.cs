using System;
using System.Linq;
using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using RiverLi.Blog.Infrastructure.Shared.Security;

namespace RiverLi.Blog.Services.Blog.Api;

/// <summary>
/// 基于 JWT 声明的 API 权限检查器，供共享库 GlobalApiAuthorizeFilter 调用。
/// 规则：Admin 角色放行；否则 perm 声明（METHOD:Route）须与请求方法+路由模板匹配；
/// 例外：已登录普通用户可发表评论（POST api/blog/comment）。
/// 公开接口由 [AllowAnonymous] 在过滤器层放行，不进入本检查器。
/// </summary>
public sealed class JwtClaimsPermissionChecker : IApiPermissionChecker
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public JwtClaimsPermissionChecker(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<bool> IsGrantedAsync(Guid userId, string method, string routeTemplate)
        => Task.FromResult(IsGranted(userId, method, routeTemplate));

    public Task<bool> HasApiPermissionAsync(Guid userId, string routePattern, string httpMethod)
        => Task.FromResult(IsGranted(userId, httpMethod, routePattern));

    private bool IsGranted(Guid userId, string? method, string? route)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return false;

        if (user.Claims.Any(c =>
                (c.Type == ClaimTypes.Role || c.Type == "role" || c.Type == "roles")
                && string.Equals(c.Value, "Admin", StringComparison.OrdinalIgnoreCase)))
            return true;

        var normalizedMethod = (method ?? string.Empty).Trim().ToUpperInvariant();
        var normalizedRoute = NormalizeRoute(route);

        // 读者评论例外：已登录即可发表，不要求 perm 声明
        if (normalizedMethod == "POST" && normalizedRoute == "api/blog/comment")
            return true;

        return user.Claims
            .Where(c => c.Type == "perm" || c.Type == "permission" || c.Type == "permissions")
            .Any(c => PermissionMatches(c.Value, normalizedMethod, normalizedRoute));
    }

    private static bool PermissionMatches(string? perm, string method, string route)
    {
        if (string.IsNullOrWhiteSpace(perm))
            return false;
        var value = perm.Trim();
        if (value == "*" || value == "*:*")
            return true;

        var separator = value.IndexOf(':');
        if (separator < 0)
            return false;

        var permMethod = value[..separator].Trim().ToUpperInvariant();
        if (permMethod != "*" && permMethod != method)
            return false;

        var permRoute = NormalizeRoute(value[(separator + 1)..]);
        if (permRoute == "*" || permRoute == route)
            return true;
        if (permRoute.EndsWith("/*", StringComparison.Ordinal)
            && route.StartsWith(permRoute[..^1], StringComparison.Ordinal))
            return true;

        // 逐段匹配：占位符段（{}）与实际值段互相兼容
        var permSegments = permRoute.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var routeSegments = route.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (permSegments.Length != routeSegments.Length)
            return false;
        for (var i = 0; i < permSegments.Length; i++)
        {
            if (permSegments[i] == "*" || permSegments[i] == "{}" || routeSegments[i] == "{}")
                continue;
            if (permSegments[i] != routeSegments[i])
                return false;
        }
        return true;
    }

    private static string NormalizeRoute(string? route)
    {
        if (string.IsNullOrWhiteSpace(route))
            return string.Empty;
        var normalized = route.Trim().Trim('/').ToLowerInvariant();
        normalized = Regex.Replace(normalized, @"\{[^}]+\}", "{}");
        return normalized.Trim('/');
    }
}
