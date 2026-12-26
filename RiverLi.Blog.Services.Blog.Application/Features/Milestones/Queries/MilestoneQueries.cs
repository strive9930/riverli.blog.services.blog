using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Milestones.Queries;

/// <summary>公开里程碑列表（仅显示项，按 sortOrder 升序、日期降序）。</summary>
public record GetMilestoneListQuery : IRequest<Result<List<MilestoneDto>>>;

/// <summary>后台里程碑分页（含隐藏项）。</summary>
public record GetMilestoneAdminPageQuery(int PageIndex = 1, int PageSize = 20)
    : IRequest<PagedResult<MilestoneDto>>;

public class GetMilestoneListHandler : IRequestHandler<GetMilestoneListQuery, Result<List<MilestoneDto>>>
{
    private readonly IRepository<Milestone, Guid> _repository;

    public GetMilestoneListHandler(IRepository<Milestone, Guid> repository) => _repository = repository;

    public async Task<Result<List<MilestoneDto>>> Handle(
        GetMilestoneListQuery request, CancellationToken cancellationToken)
    {
        var items = await _repository.AsQueryable()
            .Where(m => !m.IsDeleted && m.IsVisible)
            .OrderBy(m => m.SortOrder)
            .ThenByDescending(m => m.Date)
            .ThenByDescending(m => m.CreateTime)
            .Select(m => new MilestoneDto(m.Id, m.Date, m.Title, m.Description,
                m.ImageUrl, m.SortOrder, m.IsVisible))
            .ToListAsync(cancellationToken);
        return Result<List<MilestoneDto>>.SuccessResult(items);
    }
}

public class GetMilestoneAdminPageHandler
    : IRequestHandler<GetMilestoneAdminPageQuery, PagedResult<MilestoneDto>>
{
    private readonly IRepository<Milestone, Guid> _repository;

    public GetMilestoneAdminPageHandler(IRepository<Milestone, Guid> repository) => _repository = repository;

    public async Task<PagedResult<MilestoneDto>> Handle(
        GetMilestoneAdminPageQuery request, CancellationToken cancellationToken)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var query = _repository.AsQueryable().Where(m => !m.IsDeleted);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(m => m.SortOrder)
            .ThenByDescending(m => m.Date)
            .ThenByDescending(m => m.CreateTime)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MilestoneDto(m.Id, m.Date, m.Title, m.Description,
                m.ImageUrl, m.SortOrder, m.IsVisible))
            .ToListAsync(cancellationToken);
        return PagedResult<MilestoneDto>.SuccessResult(items, totalCount, pageIndex, pageSize);
    }
}
