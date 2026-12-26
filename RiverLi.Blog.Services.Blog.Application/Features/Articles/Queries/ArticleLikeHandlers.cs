using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.Blog.Services.Blog.Domain.Enum;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Articles.Queries;

public class GetArticleLikeCountHandler : IRequestHandler<GetArticleLikeCountQuery, Result<int>>
{
    private readonly IRepository<ArticleLike, Guid> _repository;
    private readonly IRepository<Article, Guid> _articleRepo;

    public GetArticleLikeCountHandler(IRepository<ArticleLike, Guid> repository, IRepository<Article, Guid> articleRepo)
    {
        _repository = repository;
        _articleRepo = articleRepo;
    }

    public async Task<Result<int>> Handle(GetArticleLikeCountQuery request, CancellationToken cancellationToken)
    {
        var article = await _articleRepo.GetByIdAsync(request.ArticleId, cancellationToken);
        if (article == null || article.IsDeleted || article.Status != ArticleStatus.Published)
            return Result<int>.FailResult("文章不存在");

        var count = await _repository.AsQueryable()
            .Where(l => l.ArticleId == request.ArticleId)
            .CountAsync(cancellationToken);

        return Result<int>.SuccessResult(count);
    }
}

public class CheckUserLikedHandler : IRequestHandler<CheckUserLikedQuery, Result<bool>>
{
    private readonly IRepository<ArticleLike, Guid> _repository;
    private readonly IRepository<Article, Guid> _articleRepo;

    public CheckUserLikedHandler(IRepository<ArticleLike, Guid> repository, IRepository<Article, Guid> articleRepo)
    {
        _repository = repository;
        _articleRepo = articleRepo;
    }

    public async Task<Result<bool>> Handle(CheckUserLikedQuery request, CancellationToken cancellationToken)
    {
        var article = await _articleRepo.GetByIdAsync(request.ArticleId, cancellationToken);
        if (article == null || article.IsDeleted || article.Status != ArticleStatus.Published)
            return Result<bool>.FailResult("文章不存在");

        var liked = await _repository.AsQueryable()
            .AnyAsync(l => l.ArticleId == request.ArticleId && l.UserId == request.UserId, cancellationToken);

        return Result<bool>.SuccessResult(liked);
    }
}
