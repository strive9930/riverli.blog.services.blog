using RiverLi.Blog.Services.Blog.Application.Common;
using Xunit;

namespace RiverLi.Blog.Services.Blog.Tests;

/// <summary>
/// 访客提交内容防护纯逻辑：HTML 转义、危险协议 URL 拒绝、敏感词、限流。
/// （文件上传校验在 file 服务仓库，跨仓引用会破坏单仓 CI，故不在此测，
///  由部署仓库 permission-matrix-check.sh 做部署后黑盒检查。）
/// </summary>
public class ContentModerationTests
{
    [Fact]
    public void EncodePlainText_EscapesHtml()
    {
        Assert.Equal("&lt;script&gt;alert(1)&lt;/script&gt;",
            ContentModeration.EncodePlainText("  <script>alert(1)</script>  "));
        Assert.Equal(string.Empty, ContentModeration.EncodePlainText(null));
        Assert.Null(ContentModeration.EncodePlainTextOrNull("   "));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html;base64,PHNjcmlwdD4=")]
    [InlineData("ftp://example.com/file")]
    [InlineData("not a url")]
    [InlineData("")]
    [InlineData(null)]
    public void NormalizeHttpUrl_RejectsDangerousOrInvalid(string? value)
    {
        Assert.Null(ContentModeration.NormalizeHttpUrl(value, 2000));
    }

    [Fact]
    public void NormalizeHttpUrl_NormalizesSchemeHostPortAndFragment()
    {
        Assert.Equal("https://example.com/path",
            ContentModeration.NormalizeHttpUrl("HTTPS://Example.COM:443/path#frag", 2000));
    }

    [Fact]
    public void UrlDedupKey_TreatsTrailingSlashAsSameSite()
    {
        Assert.Equal(
            ContentModeration.UrlDedupKey("https://example.com"),
            ContentModeration.UrlDedupKey("https://example.com/"));
    }

    [Fact]
    public void ContainsSensitiveWord_EmptyWordList_NeverBlocks()
    {
        var options = new ContentModerationOptions();
        Assert.False(ContentModeration.ContainsSensitiveWord(options, "anything"));
    }

    [Fact]
    public void ContainsSensitiveWord_HitsCaseInsensitively()
    {
        var options = new ContentModerationOptions { SensitiveWords = new[] { "SpamWord" } };
        Assert.True(ContentModeration.ContainsSensitiveWord(options, "this has spamword inside"));
        Assert.False(ContentModeration.ContainsSensitiveWord(options, "clean text"));
    }

    [Fact]
    public void RateLimiter_EnforcesLimitPerKey()
    {
        var key = "test:" + Guid.NewGuid().ToString("N");
        Assert.True(SubmissionRateLimiter.TryAcquire(key, limit: 2, TimeSpan.FromMinutes(1)));
        Assert.True(SubmissionRateLimiter.TryAcquire(key, limit: 2, TimeSpan.FromMinutes(1)));
        Assert.False(SubmissionRateLimiter.TryAcquire(key, limit: 2, TimeSpan.FromMinutes(1)));
        // limit<=0 视为不限流
        Assert.True(SubmissionRateLimiter.TryAcquire(key, limit: 0, TimeSpan.FromMinutes(1)));
    }
}
