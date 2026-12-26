using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using RiverLi.Blog.Services.Blog.Application.Common;
using RiverLi.Blog.Services.Blog.Application.Interfaces;

namespace RiverLi.Blog.Services.Blog.Infrastructure.Feeds;

/// <summary>
/// 鱼塘 RSS/Atom 抓取（仅 BCL：HttpClient + System.Xml.Linq）。
/// SSRF 防护：
/// 1. 仅 http/https、默认端口（80/443）、禁止 userinfo 与 localhost/*.local；
/// 2. DNS 解析后逐个校验地址，任一为内网/回环/链路本地/保留地址即拒绝整站；
/// 3. ConnectCallback 直连已校验的 IP（固定解析结果），防 DNS 重绑定（TOCTOU），
///    TLS 仍按原主机名校验证书（SNI/Host 不变）；
/// 4. 禁自动重定向，手动跟随最多 3 跳且每跳重复 1-3 校验（禁重定向到内网）；
/// 5. 单站总超时 10 秒、响应体上限 2 MiB、每源最多取 20 条；
/// 6. XML 禁 DTD/外部实体（防 XXE 与实体扩张）。
/// 标题/摘要去 HTML、解实体、折叠空白后转义并截断入库。
/// </summary>
public class RssFishpondFeedFetcher : IFishpondFeedFetcher
{
    private const int MaxRedirects = 3;
    private const int MaxResponseBytes = 2 * 1024 * 1024;
    private const int MaxEntriesPerFeed = 20;
    private static readonly TimeSpan FetchTimeout = TimeSpan.FromSeconds(10);

    public async Task<IReadOnlyList<FishpondFeedEntry>> FetchAsync(
        string rssUrl, CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(FetchTimeout);
        var ct = timeout.Token;

        var uri = ValidateFeedUri(rssUrl);
        for (var hop = 0; hop <= MaxRedirects; hop++)
        {
            var addresses = await ResolvePublicAddressesAsync(uri, ct);
            using var handler = CreatePinnedHandler(addresses, uri.Port);
            using var client = new HttpClient(handler, disposeHandler: false)
            {
                Timeout = Timeout.InfiniteTimeSpan
            };
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd("RiverLiBlog-Fishpond/1.0 (+RSS aggregator)");
            request.Headers.Accept.ParseAdd(
                "application/rss+xml, application/atom+xml, application/xml, text/xml, */*;q=0.1");

            using var response = await client.SendAsync(
                request, HttpCompletionOption.ResponseHeadersRead, ct);

            if (IsRedirect(response.StatusCode))
            {
                var location = response.Headers.Location
                    ?? throw new InvalidOperationException("RSS 源重定向缺少 Location");
                if (hop == MaxRedirects)
                    throw new InvalidOperationException("RSS 源重定向次数过多");
                uri = ValidateFeedUri(new Uri(uri, location).AbsoluteUri);
                continue;
            }

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"RSS 源返回 {(int)response.StatusCode}");

            var bytes = await ReadLimitedAsync(response, ct);
            return ParseFeed(bytes, uri);
        }

        throw new InvalidOperationException("RSS 源重定向次数过多");
    }

    // ---------- URI 与地址校验 ----------

    private static Uri ValidateFeedUri(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)
            || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri))
            throw new InvalidOperationException("RSS 地址无效");
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("RSS 地址仅允许 http/https");
        if (!string.IsNullOrEmpty(uri.UserInfo))
            throw new InvalidOperationException("RSS 地址不允许携带用户信息");
        var defaultPort = uri.Scheme == Uri.UriSchemeHttps ? 443 : 80;
        if (uri.Port != defaultPort)
            throw new InvalidOperationException("RSS 地址仅允许默认端口");
        var host = uri.Host.TrimEnd('.');
        if (host.Length == 0
            || string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("RSS 地址主机不允许");
        return new UriBuilder(uri) { Fragment = string.Empty }.Uri;
    }

    private static async Task<IPAddress[]> ResolvePublicAddressesAsync(Uri uri, CancellationToken ct)
    {
        IPAddress[] addresses;
        if (IPAddress.TryParse(uri.Host, out var literal))
        {
            addresses = new[] { literal };
        }
        else
        {
            addresses = await Dns.GetHostAddressesAsync(uri.IdnHost, AddressFamily.Unspecified, ct);
        }

        if (addresses.Length == 0)
            throw new InvalidOperationException("RSS 源域名解析无结果");
        // 任一解析结果为非公网即拒绝，防止公网/内网混合解析绕过
        if (addresses.Any(a => !IsPublicAddress(a)))
            throw new InvalidOperationException("RSS 源解析到非公网地址，已拒绝");
        return addresses;
    }

    internal static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return b[0] switch
            {
                0 => false,                                   // 0.0.0.0/8 本网络
                10 => false,                                  // 私网
                127 => false,                                 // 回环
                169 => b[1] != 254,                           // 链路本地 169.254/16
                172 => b[1] < 16 || b[1] > 31,                // 私网 172.16/12
                192 => !(b[1] == 168                          // 私网 192.168/16
                    || (b[1] == 0 && b[2] <= 2)               // 192.0.0/24、192.0.2/24 TEST-NET-1
                    || (b[1] == 88 && b[2] == 99)),           // 6to4 中继（已弃用）
                198 => !((b[1] == 18 || b[1] == 19)           // 基准测试 198.18/15
                    || (b[1] == 51 && b[2] == 100)),          // TEST-NET-2
                203 => !(b[1] == 0 && b[2] == 113),           // TEST-NET-3
                100 => b[1] < 64 || b[1] > 127,               // CGNAT 100.64/10
                >= 224 => false,                              // 组播/保留/广播
                _ => true
            };
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.IPv6Any)
                || address.IsIPv6LinkLocal || address.IsIPv6Multicast
                || address.IsIPv6SiteLocal)
                return false;
            var b = address.GetAddressBytes();
            if ((b[0] & 0xFE) == 0xFC)
                return false;                                 // 唯一本地 fc00::/7
            if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8)
                return false;                                 // 文档地址 2001:db8::/32
            // 仅接受全球单播 2000::/3
            return (b[0] & 0xE0) == 0x20;
        }

        return false;
    }

    private static SocketsHttpHandler CreatePinnedHandler(IPAddress[] addresses, int port)
        => new()
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All,
            ConnectTimeout = TimeSpan.FromSeconds(5),
            ConnectCallback = async (context, ct) =>
            {
                Exception? lastError = null;
                foreach (var address in addresses)
                {
                    var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
                    {
                        NoDelay = true
                    };
                    try
                    {
                        await socket.ConnectAsync(new IPEndPoint(address, port), ct);
                        return new NetworkStream(socket, ownsSocket: true);
                    }
                    catch (Exception ex) when (ex is SocketException or OperationCanceledException)
                    {
                        lastError = ex;
                        socket.Dispose();
                        if (ex is OperationCanceledException)
                            throw;
                    }
                }
                throw lastError ?? new SocketException((int)SocketError.NotConnected);
            }
        };

    private static bool IsRedirect(HttpStatusCode status)
        => status is HttpStatusCode.MovedPermanently or HttpStatusCode.Found
            or HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect
            or HttpStatusCode.PermanentRedirect;

    private static async Task<byte[]> ReadLimitedAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength is > MaxResponseBytes)
            throw new InvalidOperationException("RSS 响应体过大");

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > MaxResponseBytes)
                throw new InvalidOperationException("RSS 响应体过大");
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    // ---------- Feed 解析（RSS 2.0 / RSS 1.0 RDF / Atom） ----------

    private static IReadOnlyList<FishpondFeedEntry> ParseFeed(byte[] bytes, Uri feedUri)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxResponseBytes,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true
        };
        using var stream = new MemoryStream(bytes);
        using var reader = XmlReader.Create(stream, settings);
        var document = XDocument.Load(reader);
        var root = document.Root ?? throw new InvalidOperationException("RSS 内容为空");

        var itemElements = root.Descendants()
            .Where(e => e.Name.LocalName is "item" or "entry")
            .Take(MaxEntriesPerFeed);

        var entries = new List<FishpondFeedEntry>();
        var seenLinks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in itemElements)
        {
            var link = ExtractLink(item, feedUri);
            if (link == null || !seenLinks.Add(link))
                continue;

            var title = CleanText(ChildValue(item, "title"), 300);
            if (title.Length == 0)
                title = "未命名文章";
            var summary = CleanText(
                ChildValue(item, "description") ?? ChildValue(item, "summary")
                    ?? ChildValue(item, "content") ?? ChildValue(item, "encoded"),
                500);
            var publishedAt = ParsePublishedAt(
                ChildValue(item, "pubDate") ?? ChildValue(item, "published")
                    ?? ChildValue(item, "updated") ?? ChildValue(item, "date"));

            entries.Add(new FishpondFeedEntry(title, summary, link, publishedAt));
        }
        return entries;
    }

    private static string? ChildValue(XElement parent, string localName)
        => parent.Elements()
            .FirstOrDefault(e => e.Name.LocalName == localName)?.Value;

    private static string? ExtractLink(XElement item, Uri feedUri)
    {
        string? raw = null;
        foreach (var linkElement in item.Elements().Where(e => e.Name.LocalName == "link"))
        {
            var href = linkElement.Attribute("href")?.Value;
            if (!string.IsNullOrWhiteSpace(href))
            {
                var rel = linkElement.Attribute("rel")?.Value;
                if (rel == null || string.Equals(rel, "alternate", StringComparison.OrdinalIgnoreCase))
                {
                    raw = href;
                    break;
                }
                raw ??= href;
            }
            else if (!string.IsNullOrWhiteSpace(linkElement.Value))
            {
                raw = linkElement.Value;
                break;
            }
        }
        raw ??= ChildValue(item, "guid");

        if (string.IsNullOrWhiteSpace(raw)
            || !Uri.TryCreate(feedUri, raw.Trim(), out var uri))
            return null;
        // 条目链接只存不抓，但仍只允许 http/https，防 javascript:/data: 落库被前端点击执行
        return ContentModeration.NormalizeHttpUrl(uri.AbsoluteUri, 1000);
    }

    private static DateTime ParsePublishedAt(string? value)
    {
        var now = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(value)
            && DateTimeOffset.TryParse(value.Trim(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
        {
            var utc = parsed.UtcDateTime;
            // 源站时钟异常的未来时间钳制为当前，避免长期霸占鱼塘顶部
            return utc > now.AddDays(1) ? now : utc;
        }
        return now;
    }

    // ---------- 文本净化 ----------

    private static readonly Regex ScriptOrStyle = new(
        "<(script|style)[^>]*>.*?</\\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline,
        TimeSpan.FromSeconds(1));
    private static readonly Regex AnyTag = new("<[^>]+>", RegexOptions.Compiled, TimeSpan.FromSeconds(1));
    private static readonly Regex Whitespace = new("\\s+", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    /// <summary>去 HTML 标签、解实体、折叠空白，再 HTML 转义并截断（截断不切断实体）。</summary>
    private static string CleanText(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;
        var text = WebUtility.HtmlDecode(value);
        text = ScriptOrStyle.Replace(text, " ");
        text = AnyTag.Replace(text, " ");
        text = WebUtility.HtmlDecode(text);
        text = Whitespace.Replace(text, " ").Trim();

        var encoded = ContentModeration.EncodePlainText(text);
        if (encoded.Length <= maxLength)
            return encoded;
        var cut = encoded[..(maxLength - 1)];
        var lastAmp = cut.LastIndexOf('&');
        var lastSemi = cut.LastIndexOf(';');
        if (lastAmp > lastSemi)
            cut = cut[..lastAmp];
        return cut.TrimEnd() + "…";
    }
}
