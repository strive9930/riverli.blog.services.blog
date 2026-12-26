using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.Blog.Services.Blog.Domain.Enum;
using RiverLi.DDD.Core.Application.Common.Interfaces;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.FriendLinks.Queries;

public class GetFriendLinkPageHandler : IRequestHandler<GetFriendLinkPageQuery, PagedResult<FriendLinkDto>>
{
    private readonly IRepository<FriendLink, Guid> _repository;
    private readonly ICurrentUser _currentUser;

    public GetFriendLinkPageHandler(IRepository<FriendLink, Guid> repository, ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<FriendLinkDto>> Handle(GetFriendLinkPageQuery request, CancellationToken cancellationToken)
    {
        var pageIndex = System.Math.Max(1, request.PageIndex);
        var pageSize = System.Math.Clamp(request.PageSize, 1, 100);
        var query = _repository.AsQueryable().Where(f => !f.IsDeleted);
        var isAdmin = _currentUser.IsAuthenticated && _currentUser.IsInRole("Admin");

        // 仅 Admin 的后台视图可看待审核；其余一律只看已审核
        if (!request.AdminView || !isAdmin)
            query = query.Where(f => f.Status == FriendLinkStatus.Approved);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(f => f.IsTop)
            .ThenBy(f => f.SortOrder)
            .ThenByDescending(f => f.CreateTime)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FriendLinkDto(
                f.Id, f.SiteName, f.SiteDescription, f.Url,
                f.AvatarUrl, f.Owner, f.RssUrl,
                f.Status.ToString(), f.SortOrder, f.IsTop, f.CreateTime, f.GroupName
            ))
            .ToListAsync(cancellationToken);

        return PagedResult<FriendLinkDto>.SuccessResult(items, totalCount, pageIndex, pageSize);
    }
}
