using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.FriendLinks.Commands;

public class UpdateFriendLinkHandler : IRequestHandler<UpdateFriendLinkCommand, Result>
{
    private readonly IRepository<FriendLink, Guid> _repository;

    public UpdateFriendLinkHandler(IRepository<FriendLink, Guid> repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(UpdateFriendLinkCommand request, CancellationToken cancellationToken)
    {
        var link = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (link == null) return Result.FailResult("友链不存在");

        // Group: null 不修改现有分组，空字符串清空，其余去空白后落库（上限与列宽一致）
        var group = request.Group == null
            ? link.GroupName
            : (string.IsNullOrWhiteSpace(request.Group) ? null : request.Group.Trim());
        if (group is { Length: > 50 })
            return Result.FailResult("友链分组不超过 50 字", 400);

        link.Update(request.SiteName, request.SiteDescription, request.Url,
            request.AvatarUrl, request.Owner, request.RssUrl, group);

        await _repository.UpdateAsync(link, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Result.SuccessResult();
    }
}
