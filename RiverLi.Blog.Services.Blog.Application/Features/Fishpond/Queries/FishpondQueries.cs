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

namespace RiverLi.Blog.Services.Blog.Application.Features.Fishpond.Queries;

/// <summary>鱼塘公开分页。Group 为友链分组名（精确匹配），为空查全部。</summary>
public record GetFishpondPageQuery(int PageIndex = 1, int PageSize = 20, string? Group = null)
    : IRequest<PagedResult<FishpondItemDto>>;

public class GetFishpondPageHandler : IRequestHandler<GetFishpondPageQuery, PagedResult<FishpondItemDto>>
{
    private readonly IRepository<FishpondItem, Guid> _itemRepository;
    private readonly IRepository<FriendLink, Guid> _friendLinkRepository;

    public GetFishpondPageHandler(
        IRepository<FishpondItem, Guid> itemRepository,
        IRepository<FriendLink, Guid> friendLinkRepository)
    {
        _itemRepository = itemRepository;
        _friendLinkRepository = friendLinkRepository;
    }

    public async Task<PagedResult<FishpondItemDto>> Handle(
        GetFishpondPageQuery request, CancellationToken cancellationToken)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var group = string.IsNullOrWhiteSpace(request.Group) ? null : request.Group.Trim();

        // 只展示当前仍为已审核的友链条目；分组取友链现值，管理员改分组后无需等下次刷新
        var query =
            from item in _itemRepository.AsQueryable()
            join link in _friendLinkRepository.AsQueryable()
                on item.FriendLinkId equals link.Id
            where !item.IsDeleted && !link.IsDeleted && link.Status == FriendLinkStatus.Approved
            select new { Item = item, Group = link.GroupName };

        if (group != null)
            query = query.Where(x => x.Group == group);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.Item.PublishedAt)
            .ThenByDescending(x => x.Item.CreateTime)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new FishpondItemDto(
                x.Item.Id, x.Item.SourceName, x.Item.SourceUrl, x.Item.Title,
                x.Item.Summary, x.Item.Link, x.Item.PublishedAt, x.Group))
            .ToListAsync(cancellationToken);

        return PagedResult<FishpondItemDto>.SuccessResult(items, totalCount, pageIndex, pageSize);
    }
}
