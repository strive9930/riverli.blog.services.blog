using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.StaticPages.Queries;

/// <summary>公开按 slug 读取静态页（仅已发布，未发布/不存在一律 404，不泄露草稿存在性）。</summary>
public record GetStaticPageBySlugQuery(string Slug) : IRequest<Result<StaticPageDto>>;

/// <summary>后台静态页分页（含未发布）。</summary>
public record GetStaticPageAdminPageQuery(int PageIndex = 1, int PageSize = 20)
    : IRequest<PagedResult<StaticPageDto>>;

/// <summary>后台按 id 读取静态页（含未发布）。</summary>
public record GetStaticPageAdminByIdQuery(Guid Id) : IRequest<Result<StaticPageDto>>;

public class GetStaticPageBySlugHandler : IRequestHandler<GetStaticPageBySlugQuery, Result<StaticPageDto>>
{
    private readonly IRepository<StaticPage, Guid> _repository;

    public GetStaticPageBySlugHandler(IRepository<StaticPage, Guid> repository) => _repository = repository;

    public async Task<Result<StaticPageDto>> Handle(
        GetStaticPageBySlugQuery request, CancellationToken cancellationToken)
    {
        var slug = (request.Slug ?? string.Empty).Trim().ToLowerInvariant();
        var page = await _repository.AsQueryable()
            .Where(p => !p.IsDeleted && p.IsPublished && p.Slug == slug)
            .Select(p => new StaticPageDto(p.Id, p.Slug, p.Title, p.Content,
                p.IsPublished, p.SortOrder, p.UpdateTime ?? p.CreateTime))
            .FirstOrDefaultAsync(cancellationToken);
        return page == null
            ? Result<StaticPageDto>.FailResult("静态页不存在", 404)
            : Result<StaticPageDto>.SuccessResult(page);
    }
}

public class GetStaticPageAdminPageHandler
    : IRequestHandler<GetStaticPageAdminPageQuery, PagedResult<StaticPageDto>>
{
    private readonly IRepository<StaticPage, Guid> _repository;

    public GetStaticPageAdminPageHandler(IRepository<StaticPage, Guid> repository) => _repository = repository;

    public async Task<PagedResult<StaticPageDto>> Handle(
        GetStaticPageAdminPageQuery request, CancellationToken cancellationToken)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var query = _repository.AsQueryable().Where(p => !p.IsDeleted);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.SortOrder)
            .ThenByDescending(p => p.UpdateTime ?? p.CreateTime)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new StaticPageDto(p.Id, p.Slug, p.Title, p.Content,
                p.IsPublished, p.SortOrder, p.UpdateTime ?? p.CreateTime))
            .ToListAsync(cancellationToken);
        return PagedResult<StaticPageDto>.SuccessResult(items, totalCount, pageIndex, pageSize);
    }
}

public class GetStaticPageAdminByIdHandler
    : IRequestHandler<GetStaticPageAdminByIdQuery, Result<StaticPageDto>>
{
    private readonly IRepository<StaticPage, Guid> _repository;

    public GetStaticPageAdminByIdHandler(IRepository<StaticPage, Guid> repository) => _repository = repository;

    public async Task<Result<StaticPageDto>> Handle(
        GetStaticPageAdminByIdQuery request, CancellationToken cancellationToken)
    {
        var page = await _repository.AsQueryable()
            .Where(p => !p.IsDeleted && p.Id == request.Id)
            .Select(p => new StaticPageDto(p.Id, p.Slug, p.Title, p.Content,
                p.IsPublished, p.SortOrder, p.UpdateTime ?? p.CreateTime))
            .FirstOrDefaultAsync(cancellationToken);
        return page == null
            ? Result<StaticPageDto>.FailResult("静态页不存在", 404)
            : Result<StaticPageDto>.SuccessResult(page);
    }
}
