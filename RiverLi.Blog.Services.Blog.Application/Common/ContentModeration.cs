using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Microsoft.AspNetCore.Http;

namespace RiverLi.Blog.Services.Blog.Application.Common;

/// <summary>
/// 内容防护配置（appsettings / 环境变量节：ContentModeration）。
/// 例：ContentModeration__SensitiveWords__0=示例词；未配置时敏感词表为空、不拦截。
/// 限流阈值为单实例内存口径，见 <see cref="SubmissionRateLimiter"/>。
/// </summary>
public class ContentModerationOptions
{
    /// <summary>敏感词表（大小写不敏感子串匹配）。命中即拒绝提交、不落库。</summary>
    public string[] SensitiveWords { get; set; } = Array.Empty<string>();

    /// <summary>评论：每 IP（叠加登录用户）每分钟上限。</summary>
    public int CommentPerMinute { get; set; } = 5;

    /// <summary>留言：每 IP 每分钟上限。</summary>
    public int MessagePerMinute { get; set; } = 3;

    /// <summary>友链申请：每 IP 每小时上限。</summary>
    public int FriendLinkPerHour { get; set; } = 3;
}

/// <summary>
/// 访客提交内容（评论/留言/友链）的公共校验与净化。
/// 原则：纯文本字段入库前 HTML 转义，库中不存原始 HTML，前端按文本渲染也不会执行标签；
/// URL 只接受 http/https 绝对地址并规范化，拒绝 javascript:/data: 等危险协议。
/// </summary>
public static class ContentModeration
{
    /// <summary>纯文本净化：去首尾空白后 HTML 转义。null 归一为空串。</summary>
    public static string EncodePlainText(string? value)
        => WebUtility.HtmlEncode((value ?? string.Empty).Trim());

    /// <summary>可空纯文本净化：空/纯空白归一为 null。</summary>
    public static string? EncodePlainTextOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : WebUtility.HtmlEncode(value.Trim());

    /// <summary>是否命中敏感词表（任一字段）。词表为空时恒为 false。</summary>
    public static bool ContainsSensitiveWord(ContentModerationOptions options, params string?[] values)
    {
        if (options.SensitiveWords.Length == 0)
            return false;
        foreach (var word in options.SensitiveWords)
        {
            if (string.IsNullOrWhiteSpace(word))
                continue;
            foreach (var value in values)
            {
                if (!string.IsNullOrEmpty(value)
                    && value.Contains(word.Trim(), StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 校验并规范化 http/https 绝对 URL。成功返回规范化地址
    /// （小写 scheme/host、去默认端口、去 fragment）；失败返回 null。
    /// </summary>
    public static string? NormalizeHttpUrl(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength || trimmed.Any(char.IsWhiteSpace))
            return null;
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
            return null;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return null;
        if (string.IsNullOrWhiteSpace(uri.Host))
            return null;
        var builder = new UriBuilder(uri) { Fragment = string.Empty };
        if (uri.IsDefaultPort)
            builder.Port = -1;
        var normalized = builder.Uri.AbsoluteUri;
        return normalized.Length <= maxLength ? normalized : null;
    }

    /// <summary>
    /// 友链去重键：规范化 URL 再去掉尾部斜杠，使 https://a.com 与 https://a.com/ 视为同一站点。
    /// 无法规范化的历史数据退化为小写去尾斜杠的字符串比较。
    /// </summary>
    public static string UrlDedupKey(string? value)
    {
        var normalized = NormalizeHttpUrl(value, 2000);
        var key = normalized ?? (value ?? string.Empty).Trim().ToLowerInvariant();
        return key.TrimEnd('/');
    }

    /// <summary>
    /// 取客户端 IP 作为限流键。生产链路为 Nginx→网关→本服务，RemoteIpAddress 只是上游代理地址，
    /// 故优先取 X-Forwarded-For 首段、其次 X-Real-IP，最后 RemoteIpAddress。
    /// 注意：该头可被直连客户端伪造，部署时应由 Nginx/网关覆写而非透传客户端自带值。
    /// </summary>
    public static string GetClientIp(IHttpContextAccessor httpContextAccessor)
    {
        var context = httpContextAccessor.HttpContext;
        if (context == null)
            return "unknown";
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            var first = forwarded.Split(',')[0].Trim();
            if (first.Length > 0)
                return first;
        }
        var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(realIp))
            return realIp.Trim();
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}

/// <summary>
/// 基于 IP 的简单滑动窗口限流（进程内内存）。
/// 局限：单机口径——多实例部署时各实例独立计数，总量为阈值×实例数；重启清零。
/// 当前生产为单机单实例，可接受；扩容时应迁到 Redis/网关限流。
/// </summary>
public static class SubmissionRateLimiter
{
    private static readonly ConcurrentDictionary<string, Queue<DateTime>> Windows = new();
    private static readonly object Gate = new();

    /// <summary>尝试占用一次配额；窗口内已达上限返回 false（不占用）。limit&lt;=0 视为不限流。</summary>
    public static bool TryAcquire(string key, int limit, TimeSpan window)
    {
        if (limit <= 0)
            return true;
        var now = DateTime.UtcNow;
        lock (Gate)
        {
            var queue = Windows.GetOrAdd(key, _ => new Queue<DateTime>());
            while (queue.Count > 0 && now - queue.Peek() >= window)
                queue.Dequeue();
            if (queue.Count >= limit)
                return false;
            queue.Enqueue(now);
            // 防字典无限膨胀：键过多时清掉已空的窗口（低频触发，持锁内完成）
            if (Windows.Count > 10000)
            {
                foreach (var pair in Windows)
                {
                    if (pair.Value.Count == 0)
                        Windows.TryRemove(pair.Key, out _);
                }
            }
            return true;
        }
    }
}
