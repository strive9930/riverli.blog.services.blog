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
/// 邻篇查询：当前文章与邻篇都只认已发布、未删除（草稿/定时/已删除一律视为不存在，
/// 不泄露其标题）。排序口径与文章分页一致，按 CreateTime；Previous=更早、Next=更新。
/// 注：CreateTime 完全相同的文章互不为邻篇（严格小于/大于），避免同刻文章互相串位。
/// </summary>
public class GetArticleNeighborsHandler : IRequestHandler<GetArticleNeighborsQuery, Result<ArticleNeighborsDto>>
{
    private readonly IRepository<Article, Guid> _repository;

    public GetArticleNeighborsHandler(IRepository<Article, Guid> repository)
    {
        _repository = repository;
    }

    public async Task<Result<ArticleNeighborsDto>> Handle(GetArticleNeighborsQuery request, CancellationToken cancellationToken)
    {
        var published = _repository.AsQueryable()
            .Where(a => !a.IsDeleted && a.Status == ArticleStatus.Published);

        var currentCreateTime = await published
            .Where(a => a.Id == request.Id)
            .Select(a => (DateTime?)a.CreateTime)
            .FirstOrDefaultAsync(cancellationToken);
        if (currentCreateTime == null)
            return Result<ArticleNeighborsDto>.FailResult("文章不存在或未发布", 404);

        var previous = await published
            .Where(a => a.CreateTime < currentCreateTime.Value)
            .OrderByDescending(a => a.CreateTime)
            .Select(a => new ArticleNeighborDto(a.Id, a.Title, a.Slug, a.CoverUrl, a.CreateTime))
            .FirstOrDefaultAsync(cancellationToken);

        var next = await published
            .Where(a => a.CreateTime > currentCreateTime.Value)
            .OrderBy(a => a.CreateTime)
            .Select(a => new ArticleNeighborDto(a.Id, a.Title, a.Slug, a.CoverUrl, a.CreateTime))
            .FirstOrDefaultAsync(cancellationToken);

        return Result<ArticleNeighborsDto>.SuccessResult(new ArticleNeighborsDto(previous, next));
    }
}
