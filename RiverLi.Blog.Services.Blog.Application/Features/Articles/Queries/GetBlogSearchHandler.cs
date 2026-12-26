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
/// 站内搜索：文章只查已发布（标题/摘要/正文模糊匹配，标题命中优先、再按创建时间倒序），
/// 动态只查公开。防滥用：空关键词直接拒绝（不做全表扫）、关键词长度上限 100、
/// pageSize 上限 50。评论数只计已审核，与公开口径一致。
/// </summary>
public class GetBlogSearchHandler : IRequestHandler<GetBlogSearchQuery, Result<BlogSearchResultDto>>
{
    private readonly IRepository<Article, Guid> _articles;
    private readonly IRepository<Record, Guid> _records;

    public GetBlogSearchHandler(IRepository<Article, Guid> articles, IRepository<Record, Guid> records)
    {
        _articles = articles;
        _records = records;
    }

    public async Task<Result<BlogSearchResultDto>> Handle(GetBlogSearchQuery request, CancellationToken cancellationToken)
    {
        var keyword = request.Keyword?.Trim();
        if (string.IsNullOrEmpty(keyword))
            return Result<BlogSearchResultDto>.FailResult("搜索关键词不能为空", 400);
        if (keyword.Length > 100)
            return Result<BlogSearchResultDto>.FailResult("搜索关键词过长", 400);

        var type = request.Type?.Trim().ToLowerInvariant();
        if (type is not (null or "" or "all" or "article" or "record"))
            return Result<BlogSearchResultDto>.FailResult("type 仅支持 all/article/record", 400);
        var searchArticles = type is null or "" or "all" or "article";
        var searchRecords = type is null or "" or "all" or "record";

        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, 50);

        var articles = PagedResult<ArticleDto>.SuccessResult(
            Array.Empty<ArticleDto>(), 0, pageIndex, pageSize);
        if (searchArticles)
        {
            var query = _articles.AsQueryable()
                .Where(a => !a.IsDeleted
                    && a.Status == ArticleStatus.Published
                    && (a.Title.Contains(keyword)
                        || a.Summary.Contains(keyword)
                        || a.Content.Contains(keyword)));
            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(a => a.Title.Contains(keyword))
                .ThenByDescending(a => a.CreateTime)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new ArticleDto(
                    a.Id, a.Title, a.Slug, a.Summary, a.CoverUrl, a.AuthorName,
                    a.Status.ToString(), a.Category != null ? a.Category.Name : null,
                    a.Tags.Select(t => t.Tag!.Name).ToList(),
                    a.ViewCount,
                    a.Comments.Count(c => !c.IsDeleted && c.Status == CommentStatus.Approved),
                    a.CreateTime, a.ScheduledPublishTime))
                .ToListAsync(cancellationToken);
            articles = PagedResult<ArticleDto>.SuccessResult(items, total, pageIndex, pageSize);
        }

        var records = PagedResult<RecordDto>.SuccessResult(
            Array.Empty<RecordDto>(), 0, pageIndex, pageSize);
        if (searchRecords)
        {
            var query = _records.AsQueryable()
                .Where(r => !r.IsDeleted && r.IsPublic && r.Content.Contains(keyword));
            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(r => r.CreateTime)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new RecordDto(r.Id, r.Content, r.ImageUrls, r.Location, r.IsPublic, r.CreateTime))
                .ToListAsync(cancellationToken);
            records = PagedResult<RecordDto>.SuccessResult(items, total, pageIndex, pageSize);
        }

        return Result<BlogSearchResultDto>.SuccessResult(
            new BlogSearchResultDto(keyword, articles, records));
    }
}
