using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.DDD.Core.Application.Common.Interfaces;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Records.Queries;

public record GetRecordPageQuery(int PageIndex = 1, int PageSize = 20, bool AdminView = false, string? Keyword = null) : IRequest<PagedResult<RecordDto>>;

public class GetRecordPageHandler : IRequestHandler<GetRecordPageQuery, PagedResult<RecordDto>>
{
    private readonly IRepository<Record, Guid> _repository;
    private readonly ICurrentUser _currentUser;

    public GetRecordPageHandler(IRepository<Record, Guid> repository, ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<RecordDto>> Handle(GetRecordPageQuery request, CancellationToken cancellationToken)
    {
        var pageIndex = System.Math.Max(1, request.PageIndex);
        var pageSize = System.Math.Clamp(request.PageSize, 1, 100);
        var keyword = request.Keyword?.Trim();
        if (keyword != null && keyword.Length > 100)
            keyword = keyword[..100];

        var query = _repository.AsQueryable().Where(r => !r.IsDeleted);
        var isAdmin = _currentUser.IsAuthenticated && _currentUser.IsInRole("Admin");

        // 仅 Admin 的后台视图可看私密动态；其余一律只看公开（关键词搜索同样受此约束）
        if (!request.AdminView || !isAdmin)
            query = query.Where(r => r.IsPublic);

        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(r => r.Content.Contains(keyword));

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.CreateTime)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RecordDto(r.Id, r.Content, r.ImageUrls, r.Location, r.IsPublic, r.CreateTime))
            .ToListAsync(cancellationToken);

        return PagedResult<RecordDto>.SuccessResult(items, totalCount, pageIndex, pageSize);
    }
}
