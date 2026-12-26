using System.Security.Claims;
using RiverLi.Blog.Services.Blog.Api;
using Xunit;

namespace RiverLi.Blog.Services.Blog.Tests;

/// <summary>
/// JWT perm 权限检查器：未登录拒绝、Admin 放行、perm 精确/占位符匹配、
/// 方法不匹配拒绝、已登录读者评论例外。
/// </summary>
public class JwtClaimsPermissionCheckerTests
{
    private static JwtClaimsPermissionChecker Checker(bool authenticated, params Claim[] claims) =>
        new(HttpContextFactory.CreateAccessor(authenticated, claims));

    [Fact]
    public async Task Anonymous_IsDenied()
    {
        var checker = Checker(authenticated: false);
        Assert.False(await checker.IsGrantedAsync(Guid.NewGuid(), "POST", "api/blog/article"));
    }

    [Fact]
    public async Task Admin_IsGrantedForAnyRoute()
    {
        var checker = Checker(authenticated: true, new Claim(ClaimTypes.Role, "Admin"));
        Assert.True(await checker.IsGrantedAsync(Guid.NewGuid(), "DELETE", "api/blog/article/{id}"));
    }

    [Theory]
    [InlineData("POST:api/blog/article", "POST", "api/blog/article", true)]
    [InlineData("PUT:api/blog/article/{id}", "PUT", "api/blog/article/{articleId}", true)]
    [InlineData("POST:api/blog/article", "DELETE", "api/blog/article", false)]
    [InlineData("POST:api/blog/article", "POST", "api/blog/category", false)]
    [InlineData("*:*", "DELETE", "api/blog/article/{id}", true)]
    [InlineData("POST:/API/Blog/Article/", "post", "/api/blog/article", true)]
    public async Task PermClaim_Matching(string perm, string method, string route, bool expected)
    {
        var checker = Checker(authenticated: true, new Claim("perm", perm));
        Assert.Equal(expected, await checker.IsGrantedAsync(Guid.NewGuid(), method, route));
    }

    [Fact]
    public async Task AuthenticatedReader_CanPostComment_WithoutPerm()
    {
        var checker = Checker(authenticated: true,
            new Claim(ClaimTypes.NameIdentifier, "reader-1"));
        Assert.True(await checker.IsGrantedAsync(Guid.NewGuid(), "POST", "api/blog/comment"));
        Assert.False(await checker.IsGrantedAsync(Guid.NewGuid(), "POST", "api/blog/article"));
    }
}
