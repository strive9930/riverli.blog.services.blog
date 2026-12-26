using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using RiverLi.Blog.Services.Blog.Api;
using Xunit;

namespace RiverLi.Blog.Services.Blog.Tests;

/// <summary>
/// 内部接口密钥校验（Quartz 回调）：配置缺失 fail-closed，
/// 无头/错头拒绝，正确密钥放行。测试密钥为虚构值。
/// </summary>
public class InternalSecretValidatorTests
{
    private const string TestSecret = "unit-test-only-secret";

    private static IConfiguration ConfigWithSecret(string? secret)
    {
        var values = new Dictionary<string, string?>();
        if (secret is not null)
            values["Internal:Secret"] = secret;
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static HttpRequest RequestWithHeader(string? headerValue)
    {
        var context = new DefaultHttpContext();
        if (headerValue is not null)
            context.Request.Headers["X-Internal-Secret"] = headerValue;
        return context.Request;
    }

    [Fact]
    public void CorrectSecret_IsAuthorized()
    {
        Assert.True(InternalSecretValidator.IsAuthorized(
            RequestWithHeader(TestSecret), ConfigWithSecret(TestSecret)));
    }

    [Theory]
    [InlineData("wrong-secret")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void WrongOrMissingHeader_IsRejected(string? headerValue)
    {
        Assert.False(InternalSecretValidator.IsAuthorized(
            RequestWithHeader(headerValue), ConfigWithSecret(TestSecret)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingConfiguration_FailsClosed(string? configuredSecret)
    {
        Assert.False(InternalSecretValidator.IsAuthorized(
            RequestWithHeader(TestSecret), ConfigWithSecret(configuredSecret)));
    }
}
