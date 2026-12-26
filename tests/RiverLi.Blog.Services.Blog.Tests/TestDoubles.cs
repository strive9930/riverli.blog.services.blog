using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using RiverLi.DDD.Core.Application.Common.Interfaces;

namespace RiverLi.Blog.Services.Blog.Tests;

/// <summary>测试用 ICurrentUser 替身，不依赖真实 JWT/数据库。</summary>
internal sealed class FakeCurrentUser : ICurrentUser
{
    private readonly string[] _roles;

    public FakeCurrentUser(bool isAuthenticated, params string[] roles)
    {
        IsAuthenticated = isAuthenticated;
        _roles = roles;
    }

    public bool IsAuthenticated { get; }
    public string? Id => IsAuthenticated ? "test-user-id" : null;
    public string? UserName => IsAuthenticated ? "tester" : null;
    public string? Email => null;
    public IEnumerable<Claim> Claims => Array.Empty<Claim>();
    public T GetUserId<T>() => default!;
    public bool IsInRole(string role) =>
        _roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
}

internal static class HttpContextFactory
{
    /// <summary>构造带指定声明的 HttpContext；authenticated=false 时为匿名。</summary>
    public static IHttpContextAccessor CreateAccessor(bool authenticated, params Claim[] claims)
    {
        var identity = authenticated
            ? new ClaimsIdentity(claims, authenticationType: "TestAuth")
            : new ClaimsIdentity();
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        return new HttpContextAccessor { HttpContext = context };
    }
}
