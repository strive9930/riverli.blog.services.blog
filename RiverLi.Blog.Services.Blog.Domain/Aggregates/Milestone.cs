using System;
using RiverLi.DDD.Core.Domain.Common;

namespace RiverLi.Blog.Services.Blog.Domain.Aggregates;

/// <summary>里程碑时间轴条目（公开仅展示 IsVisible=true）。Date 只取日期语义。</summary>
public class Milestone : BaseEntity<Guid>, IAggregateRoot
{
    public DateTime Date { get; private set; }
    public string Title { get; private set; }
    public string? Description { get; private set; }
    public string? ImageUrl { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsVisible { get; private set; }

    private Milestone() { }

    public Milestone(DateTime date, string title, string? description, string? imageUrl,
        int sortOrder, bool isVisible)
    {
        Id = Guid.NewGuid();
        Date = date.Date;
        Title = title;
        Description = description;
        ImageUrl = imageUrl;
        SortOrder = sortOrder;
        IsVisible = isVisible;
    }

    public void Update(DateTime date, string title, string? description, string? imageUrl,
        int sortOrder, bool isVisible)
    {
        Date = date.Date;
        Title = title;
        Description = description;
        ImageUrl = imageUrl;
        SortOrder = sortOrder;
        IsVisible = isVisible;
        UpdateModifyTime();
    }
}
