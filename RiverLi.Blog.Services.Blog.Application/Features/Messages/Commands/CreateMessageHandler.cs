using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using RiverLi.Blog.Services.Blog.Application.Common;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Messages.Commands;

/// <summary>
/// 提交留言（匿名）：落库默认待审核（Message 构造 Pending，复用 CommentStatus），
/// 后台经现有 PUT {id}/audit 审核。防护：长度上限（昵称 50/内容 500/联系方式 200，
/// 与 EF 配置一致）、敏感词拒绝、纯文本 HTML 转义入库、IP 限流（默认 3 次/分钟）。
/// </summary>
public class CreateMessageHandler : IRequestHandler<CreateMessageCommand, Result<Guid>>
{
    private readonly IRepository<Message, Guid> _repository;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ContentModerationOptions _options;

    public CreateMessageHandler(
        IRepository<Message, Guid> repository,
        IHttpContextAccessor httpContextAccessor,
        IOptions<ContentModerationOptions> options)
    {
        _repository = repository;
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
    }

    public async Task<Result<Guid>> Handle(CreateMessageCommand request, CancellationToken cancellationToken)
    {
        var nickname = request.Nickname?.Trim() ?? string.Empty;
        var content = request.Content?.Trim() ?? string.Empty;
        var contact = request.Contact?.Trim();

        if (nickname.Length == 0 || content.Length == 0)
            return Result<Guid>.FailResult("昵称和留言内容不能为空", 400);
        if (nickname.Length > 50 || content.Length > 500 || (contact?.Length ?? 0) > 200)
            return Result<Guid>.FailResult("昵称不超过 50 字、留言不超过 500 字、联系方式不超过 200 字", 400);

        if (ContentModeration.ContainsSensitiveWord(_options, nickname, content, contact))
            return Result<Guid>.FailResult("内容包含不允许的词语", 400);

        var ip = ContentModeration.GetClientIp(_httpContextAccessor);
        if (!SubmissionRateLimiter.TryAcquire($"message:{ip}", _options.MessagePerMinute, TimeSpan.FromMinutes(1)))
            return Result<Guid>.FailResult("留言过于频繁，请稍后再试", 429);

        var encodedNickname = ContentModeration.EncodePlainText(nickname);
        var encodedContent = ContentModeration.EncodePlainText(content);
        var encodedContact = ContentModeration.EncodePlainTextOrNull(contact);
        if (encodedNickname.Length > 50 || encodedContent.Length > 500 || (encodedContact?.Length ?? 0) > 200)
            return Result<Guid>.FailResult("内容过长", 400);

        var message = new Message(encodedNickname, encodedContent, encodedContact);
        await _repository.AddAsync(message, cancellationToken);
        var saved = await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        if (!saved)
            return Result<Guid>.FailResult("留言保存失败，请重试", 500);
        return Result<Guid>.SuccessResult(message.Id, "留言已提交，待审核");
    }
}
