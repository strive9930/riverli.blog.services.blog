using System.Security.Claims;
using RiverLi.Blog.Services.Blog.Application.Common;
using Xunit;

namespace RiverLi.Blog.Services.Blog.Tests;

/// <summary>
/// 草稿/定时文章可见性策略（P0 安全封口核心纯逻辑）：
/// 匿名与普通读者不可见未发布内容，Admin 或文章管理 perm 可见。
/// </summary>
public class ArticleAccessPolicyTests
{
    [Fact]
    public void Anonymous_CannotViewUnpublished()
    {
        var result = ArticleAccessPolicy.CanViewUnpublished(
            new FakeCurrentUser(isAuthenticated: false),
            HttpContextFactory.CreateAccessor(authenticated: false));

        Assert.False(result);
    }

    [Fact]
    public void AuthenticatedReader_WithoutPerm_CannotViewUnpublished()
    {
        var result = ArticleAccessPolicy.CanViewUnpublished(
            new FakeCurrentUser(isAuthenticated: true),
            HttpContextFactory.CreateAccessor(authenticated: true,
                new Claim(ClaimTypes.NameIdentifier, "reader-1")));

        Assert.False(result);
    }

    [Fact]
    public void AdminRoleClaim_CanViewUnpublished()
    {
        var result = ArticleAccessPolicy.CanViewUnpublished(
            new FakeCurrentUser(isAuthenticated: true),
            HttpContextFactory.CreateAccessor(authenticated: true,
                new Claim(ClaimTypes.Role, "Admin")));

        Assert.True(result);
    }

    [Fact]
    public void CurrentUserAdminRole_CanViewUnpublished()
    {
        var result = ArticleAccessPolicy.CanViewUnpublished(
            new FakeCurrentUser(isAuthenticated: true, "Admin"),
            HttpContextFactory.CreateAccessor(authenticated: true));

        Assert.True(result);
    }

    [Theory]
    [InlineData("POST:api/blog/article")]
    [InlineData("PUT:api/blog/article/{id}")]
    [InlineData("*")]
    [InlineData("*:*")]
    public void ArticleManagementPerm_CanViewUnpublished(string perm)
    {
        var result = ArticleAccessPolicy.CanViewUnpublished(
            new FakeCurrentUser(isAuthenticated: true),
            HttpContextFactory.CreateAccessor(authenticated: true, new Claim("perm", perm)));

        Assert.True(result);
    }

    [Theory]
    [InlineData("POST:api/blog/article/{id}/like")]
    [InlineData("POST:api/blog/article/{id}/view")]
    [InlineData("GET:api/blog/article/{id}/liked")]
    [InlineData("POST:api/blog/comment")]
    [InlineData("")]
    public void NonManagementPerm_CannotViewUnpublished(string perm)
    {
        var result = ArticleAccessPolicy.CanViewUnpublished(
            new FakeCurrentUser(isAuthenticated: true),
            HttpContextFactory.CreateAccessor(authenticated: true, new Claim("perm", perm)));

        Assert.False(result);
    }
}
