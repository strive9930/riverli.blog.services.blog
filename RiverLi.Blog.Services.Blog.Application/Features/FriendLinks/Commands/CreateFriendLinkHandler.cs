using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RiverLi.Blog.Services.Blog.Application.Common;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.Blog.Services.Blog.Domain.Enum;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.FriendLinks.Commands;

/// <summary>
/// 友链申请（门户匿名入口）：落库为待审核（FriendLink 构造默认 Pending），
/// 后台经现有 PUT {id}/audit 审核。防护：字段长度（与 EF 配置一致）、
/// URL 仅 http/https 并规范化、同 URL 待审核/已通过防重复（已拒绝可重申）、
/// 纯文本 HTML 转义入库、敏感词拒绝、IP 限流（默认 3 次/小时）。
/// Owner 未填时以站点名兜底，兼容只填名称/地址/描述/头像的申请表单。
/// </summary>
public class CreateFriendLinkHandler : IRequestHandler<CreateFriendLinkCommand, Result<Guid>>
{
    private readonly IRepository<FriendLink, Guid> _repository;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ContentModerationOptions _options;

    public CreateFriendLinkHandler(
        IRepository<FriendLink, Guid> repository,
        IHttpContextAccessor httpContextAccessor,
        IOptions<ContentModerationOptions> options)
    {
        _repository = repository;
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
    }

    public async Task<Result<Guid>> Handle(CreateFriendLinkCommand request, CancellationToken cancellationToken)
    {
        var siteName = request.SiteName?.Trim() ?? string.Empty;
        var description = request.SiteDescription?.Trim() ?? string.Empty;
        var owner = request.Owner?.Trim() ?? string.Empty;
        if (owner.Length == 0)
            owner = siteName.Length > 50 ? siteName[..50] : siteName;

        if (siteName.Length is 0 or > 100)
            return Result<Guid>.FailResult("站点名称不能为空且不超过 100 字", 400);
        if (description.Length > 300)
            return Result<Guid>.FailResult("站点描述不超过 300 字", 400);
        if (owner.Length > 50)
            return Result<Guid>.FailResult("站长名称不超过 50 字", 400);

        var url = ContentModeration.NormalizeHttpUrl(request.Url, 500);
        if (url == null)
            return Result<Guid>.FailResult("站点地址须为 http/https 绝对地址", 400);
        string? avatarUrl = null;
        if (!string.IsNullOrWhiteSpace(request.AvatarUrl))
        {
            avatarUrl = ContentModeration.NormalizeHttpUrl(request.AvatarUrl, 1000);
            if (avatarUrl == null)
                return Result<Guid>.FailResult("头像地址须为 http/https 绝对地址", 400);
        }
        string? rssUrl = null;
        if (!string.IsNullOrWhiteSpace(request.RssUrl))
        {
            rssUrl = ContentModeration.NormalizeHttpUrl(request.RssUrl, 500);
            if (rssUrl == null)
                return Result<Guid>.FailResult("RSS 地址须为 http/https 绝对地址", 400);
        }

        if (ContentModeration.ContainsSensitiveWord(_options, siteName, description, owner))
            return Result<Guid>.FailResult("内容包含不允许的词语", 400);

        var ip = ContentModeration.GetClientIp(_httpContextAccessor);
        if (!SubmissionRateLimiter.TryAcquire($"friendlink:{ip}", _options.FriendLinkPerHour, TimeSpan.FromHours(1)))
            return Result<Guid>.FailResult("申请过于频繁，请稍后再试", 429);

        // 防重复：同 URL 已有待审核/已通过记录则拒绝（已拒绝/已删除允许重新申请）
        var dedupKey = ContentModeration.UrlDedupKey(url);
        var existingUrls = await _repository.AsQueryable()
            .Where(f => !f.IsDeleted
                && (f.Status == FriendLinkStatus.Pending || f.Status == FriendLinkStatus.Approved))
            .Select(f => f.Url)
            .ToListAsync(cancellationToken);
        if (existingUrls.Any(u => ContentModeration.UrlDedupKey(u) == dedupKey))
            return Result<Guid>.FailResult("该站点已提交申请或已被收录", 409);

        // 转义后长度仍须落在列宽内（大量 <>& 会膨胀），超限拒绝而非截断
        var encodedName = ContentModeration.EncodePlainText(siteName);
        var encodedDescription = ContentModeration.EncodePlainText(description);
        var encodedOwner = ContentModeration.EncodePlainText(owner);
        if (encodedName.Length > 100 || encodedDescription.Length > 300 || encodedOwner.Length > 50)
            return Result<Guid>.FailResult("内容过长", 400);

        var link = new FriendLink(
            encodedName, encodedDescription, url, avatarUrl, encodedOwner, rssUrl); 

        await _repository.AddAsync(link, cancellationToken);
        var saved = await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        if (!saved)
            return Result<Guid>.FailResult("申请保存失败，请重试", 500);
        return Result<Guid>.SuccessResult(link.Id, "申请已提交，待审核");
    }
}
