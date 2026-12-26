using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.Blog.Services.Blog.Domain.Enum;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Articles.Queries;

/// <summary>
/// 站点统计汇总（公开只读）。统一口径：
/// 文章=已发布且未删除；分类/标签=未删除总数（含空）；
/// 评论=已审核、未删除且所属文章已发布；分类占比分母=已发布文章总数；
/// 归档按 CreateTime 的 UTC 年分组。草稿/定时/待审核内容不进入任何计数。
/// </summary>
public class GetBlogStatisticsHandler : IRequestHandler<GetBlogStatisticsQuery, Result<BlogStatisticsDto>>
{
    private readonly IRepository<Article, Guid> _articles;
    private readonly IRepository<Category, Guid> _categories;
    private readonly IRepository<Tag, Guid> _tags;
    private readonly IRepository<Comment, Guid> _comments;

    public GetBlogStatisticsHandler(
        IRepository<Article, Guid> articles,
        IRepository<Category, Guid> categories,
        IRepository<Tag, Guid> tags,
        IRepository<Comment, Guid> comments)
    {
        _articles = articles;
        _categories = categories;
        _tags = tags;
        _comments = comments;
    }

    public async Task<Result<BlogStatisticsDto>> Handle(GetBlogStatisticsQuery request, CancellationToken cancellationToken)
    {
        var publishedArticles = _articles.AsQueryable()
            .Where(a => !a.IsDeleted && a.Status == ArticleStatus.Published);

        var articleCount = await publishedArticles.CountAsync(cancellationToken);
        var categoryCount = await _categories.AsQueryable()
            .CountAsync(c => !c.IsDeleted, cancellationToken);
        var tagCount = await _tags.AsQueryable()
            .CountAsync(t => !t.IsDeleted, cancellationToken);
        var commentCount = await _comments.AsQueryable()
            .CountAsync(c => !c.IsDeleted
                && c.Status == CommentStatus.Approved
                && publishedArticles.Any(a => a.Id == c.ArticleId), cancellationToken);

        // 分类文章数：含空分类（计数 0），占比在内存计算避免除零与精度问题
        var categoryRows = await _categories.AsQueryable()
            .Where(c => !c.IsDeleted)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Slug,
                Count = publishedArticles.Count(a => a.CategoryId == c.Id)
            })
            .ToListAsync(cancellationToken);
        var categories = categoryRows
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryStatDto(
                c.Id, c.Name, c.Slug, c.Count,
                articleCount == 0 ? 0 : Math.Round(c.Count * 100.0 / articleCount, 2)))
            .ToList();

        var archiveRows = await publishedArticles
            .GroupBy(a => a.CreateTime.Year)
            .Select(g => new { Year = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var archives = archiveRows
            .OrderByDescending(g => g.Year)
            .Select(g => new YearArchiveDto(g.Year, g.Count))
            .ToList();

        return Result<BlogStatisticsDto>.SuccessResult(new BlogStatisticsDto(
            articleCount, categoryCount, tagCount, commentCount, categories, archives));
    }
}
