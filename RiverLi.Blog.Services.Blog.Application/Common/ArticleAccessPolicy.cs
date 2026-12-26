using System;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using RiverLi.DDD.Core.Application.Common.Interfaces;

namespace RiverLi.Blog.Services.Blog.Application.Common;

/// <summary>
/// 文章未发布内容（草稿/定时）的可见性判定。
/// 仅 Admin 角色，或持有文章相关 perm 声明（METHOD:Route）的已登录用户可查看；
/// 其余请求（含匿名、普通读者）一律只能看到已发布文章。
/// </summary>
public static class ArticleAccessPolicy
{
    public static bool CanViewUnpublished(ICurrentUser currentUser, IHttpContextAccessor httpContextAccessor)
    {
        var user = httpContextAccessor.HttpContext?.User;
        var isAuthenticated = currentUser.IsAuthenticated
            || user?.Identity?.IsAuthenticated == true;
        if (!isAuthenticated)
            return false;

        if (currentUser.IsInRole("Admin"))
            return true;

        if (user == null)
            return false;

        var isAdmin = user.Claims.Any(c =>
            (c.Type == ClaimTypes.Role || c.Type == "role" || c.Type == "roles")
            && string.Equals(c.Value, "Admin", StringComparison.OrdinalIgnoreCase));
        if (isAdmin)
            return true;

        // perm 声明形如 POST:api/blog/article；点赞/阅读量等公开动作不算文章管理权限
        return user.Claims
            .Where(c => c.Type == "perm" || c.Type == "permission" || c.Type == "permissions")
            .Any(c => IsArticleManagementPermission(c.Value));
    }

    private static bool IsArticleManagementPermission(string? perm)
    {
        if (string.IsNullOrWhiteSpace(perm))
            return false;
        if (perm.Trim() == "*" || perm.Trim() == "*:*")
            return true;

        var separator = perm.IndexOf(':');
        var route = (separator >= 0 ? perm[(separator + 1)..] : perm)
            .Trim().Trim('/').ToLowerInvariant();

        if (!route.Contains("blog/article"))
            return false;
        return !route.Contains("/like") && !route.Contains("/view") && !route.Contains("/liked");
    }
}
