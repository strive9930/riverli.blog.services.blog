using System;
using RiverLi.DDD.Core.Domain.Common;

namespace RiverLi.Blog.Services.Blog.Domain.Aggregates;

/// <summary>
/// 后台可配置静态页（如关于/设备），按 Slug 公开访问，仅 IsPublished=true 对外。
/// Content 为管理员撰写的 Markdown/HTML 原文，信任边界为管理员账号，前端渲染时仍应做 XSS 净化。
/// </summary>
public class StaticPage : BaseEntity<Guid>, IAggregateRoot
{
    public string Slug { get; private set; }
    public string Title { get; private set; }
    public string Content { get; private set; }
    public bool IsPublished { get; private set; }
    public int SortOrder { get; private set; }

    private StaticPage() { }

    public StaticPage(string slug, string title, string content, bool isPublished, int sortOrder)
    {
        Id = Guid.NewGuid();
        Slug = slug;
        Title = title;
        Content = content;
        IsPublished = isPublished;
        SortOrder = sortOrder;
    }

    public void Update(string slug, string title, string content, bool isPublished, int sortOrder)
    {
        Slug = slug;
        Title = title;
        Content = content;
        IsPublished = isPublished;
        SortOrder = sortOrder;
        IsDeleted = false;
        DeleteTime = null;
        UpdateModifyTime();
    }
}
