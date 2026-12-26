using System;
using RiverLi.DDD.Core.Domain.Common;

namespace RiverLi.Blog.Services.Blog.Domain.Aggregates;

/// <summary>
/// 鱼塘条目：已审核友链 RSS 聚合抓取的一篇文章快照。
/// Title/Summary 入库前已去 HTML 并转义（见抓取实现），LinkHash 为 Link 的 SHA-256（小写十六进制），
/// 用于按链接去重（Link 本身过长不适合建唯一索引）。
/// </summary>
public class FishpondItem : BaseEntity<Guid>, IAggregateRoot
{
    public Guid FriendLinkId { get; private set; }
    public string SourceName { get; private set; }
    public string SourceUrl { get; private set; }
    public string Title { get; private set; }
    public string Summary { get; private set; }
    public string Link { get; private set; }
    public string LinkHash { get; private set; }
    public DateTime PublishedAt { get; private set; }
    public string? GroupName { get; private set; }

    private FishpondItem() { }

    public FishpondItem(Guid friendLinkId, string sourceName, string sourceUrl, string title,
        string summary, string link, string linkHash, DateTime publishedAt, string? groupName)
    {
        Id = Guid.NewGuid();
        FriendLinkId = friendLinkId;
        SourceName = sourceName;
        SourceUrl = sourceUrl;
        Title = title;
        Summary = summary;
        Link = link;
        LinkHash = linkHash;
        PublishedAt = publishedAt;
        GroupName = groupName;
    }

    /// <summary>刷新时更新快照；若此前被清理（软删除）而再次出现在源站 feed 中则恢复显示。</summary>
    public void UpdateFromFeed(Guid friendLinkId, string sourceName, string sourceUrl, string title,
        string summary, string link, DateTime publishedAt, string? groupName)
    {
        FriendLinkId = friendLinkId;
        SourceName = sourceName;
        SourceUrl = sourceUrl;
        Title = title;
        Summary = summary;
        Link = link;
        PublishedAt = publishedAt;
        GroupName = groupName;
        IsDeleted = false;
        DeleteTime = null;
        UpdateModifyTime();
    }
}
