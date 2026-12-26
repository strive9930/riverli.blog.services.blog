using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace RiverLi.Blog.Services.Blog.Application.Interfaces;

/// <summary>从单个友链 RSS/Atom 源抓到的一篇文章（标题/摘要已去 HTML、转义、截断）。</summary>
public record FishpondFeedEntry(string Title, string Summary, string Link, DateTime PublishedAt);

/// <summary>
/// 鱼塘 RSS 抓取（实现位于 Infrastructure，含 SSRF 防护：仅 http/https 默认端口、
/// DNS 解析后禁内网/回环/链路本地并固定连接 IP 防重绑定、重定向逐跳复检、
/// 超时与响应大小上限）。单站失败抛异常，由调用方跳过该站不影响整体。
/// </summary>
public interface IFishpondFeedFetcher
{
    Task<IReadOnlyList<FishpondFeedEntry>> FetchAsync(string rssUrl, CancellationToken cancellationToken = default);
}
