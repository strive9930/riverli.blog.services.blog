using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RiverLi.Blog.Services.Blog.Application.Common;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.Blog.Services.Blog.Domain.Enum;
using RiverLi.DDD.Core.Application.Common.Interfaces;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Articles.Queries;

public class GetArticleBySlugHandler : IRequestHandler<GetArticleBySlugQuery, Result<ArticleDetailDto>>
{
    private readonly IRepository<Article, Guid> _repository;
    private readonly IMemoryCache _cache;
    private readonly ICurrentUser _currentUser;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public GetArticleBySlugHandler(IRepository<Article, Guid> repository, IMemoryCache cache, ICurrentUser currentUser, IHttpContextAccessor httpContextAccessor)
    {
        _repository = repository;
        _cache = cache;
        _currentUser = currentUser;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<Result<ArticleDetailDto>> Handle(GetArticleBySlugQuery request, CancellationToken cancellationToken)
    {
        var canViewUnpublished = ArticleAccessPolicy.CanViewUnpublished(_currentUser, _httpContextAccessor);
        var cacheKey = $"article_slug_{request.Slug}_{canViewUnpublished}";

        // TODO: 缓存暂时关闭
        // if (_cache.TryGetValue<ArticleDetailDto>(cacheKey, out var cached))
        //     return Result<ArticleDetailDto>.SuccessResult(cached);

        var article = await _repository
            .AsQueryable()
            .Where(a => !a.IsDeleted && a.Slug == request.Slug
                && (canViewUnpublished || a.Status == ArticleStatus.Published))
            .Select(a => new ArticleDetailDto(
                a.Id, a.Title, a.Slug, a.Content, a.Summary, a.CoverUrl,
                a.AuthorId, a.AuthorName, a.Status.ToString(),
                a.CategoryId, a.Category != null ? a.Category.Name : null,
                a.Tags.Select(t => new TagDto(t.TagId, t.Tag!.Name, t.Tag.Slug, 0)).ToList(),
                a.ViewCount, a.Comments.Count, a.CreateTime, a.UpdateTime, a.ScheduledPublishTime
            ))
            .FirstOrDefaultAsync(cancellationToken);

        if (article == null)
            return Result<ArticleDetailDto>.FailResult("文章不存在");

        // _cache.Set(cacheKey, article, TimeSpan.FromMinutes(3));
        return Result<ArticleDetailDto>.SuccessResult(article);
    }
}
