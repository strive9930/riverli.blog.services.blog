using System;
using RiverLi.DDD.Core.Domain.Common;

namespace RiverLi.Blog.Services.Blog.Domain.Aggregates;

/// <summary>站内相册（公开仅展示 IsVisible=true）。CoverUrl 为 file 服务上传后返回的 URL，本服务只存地址。</summary>
public class Album : BaseEntity<Guid>, IAggregateRoot
{
    public string Title { get; private set; }
    public string? Description { get; private set; }
    public string? CoverUrl { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsVisible { get; private set; }

    private Album() { }

    public Album(string title, string? description, string? coverUrl, int sortOrder, bool isVisible)
    {
        Id = Guid.NewGuid();
        Title = title;
        Description = description;
        CoverUrl = coverUrl;
        SortOrder = sortOrder;
        IsVisible = isVisible;
    }

    public void Update(string title, string? description, string? coverUrl, int sortOrder, bool isVisible)
    {
        Title = title;
        Description = description;
        CoverUrl = coverUrl;
        SortOrder = sortOrder;
        IsVisible = isVisible;
        UpdateModifyTime();
    }
}
