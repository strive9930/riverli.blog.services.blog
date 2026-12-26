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
using RiverLi.DDD.Core.Application.Common.Interfaces;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Comments.Commands;

/// <summary>
/// 提交评论：保持现有体验——需登录（不开放匿名评论）、落库默认待审核（Comment 构造 Pending）。
/// 防护：只能评论已发布文章、长度上限 1000（与 EF 配置一致）、敏感词拒绝、
/// 内容与昵称 HTML 转义入库、IP+用户双键限流（默认 5 次/分钟）。
/// </summary>
public class CreateCommentHandler : IRequestHandler<CreateCommentCommand, Result<Guid>>
{
    private readonly IRepository<Comment, Guid> _repository;
    private readonly IRepository<Article, Guid> _articles;
    private readonly ICurrentUser _currentUser;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ContentModerationOptions _options;

    public CreateCommentHandler(
        IRepository<Comment, Guid> repository,
        IRepository<Article, Guid> articles,
        ICurrentUser currentUser,
        IHttpContextAccessor httpContextAccessor,
        IOptions<ContentModerationOptions> options)
    {
        _repository = repository;
        _articles = articles;
        _currentUser = currentUser;
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
    }

    public async Task<Result<Guid>> Handle(CreateCommentCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.Id == null)
            return Result<Guid>.FailResult("请先登录后再评论", 401);

        var content = request.Content?.Trim() ?? string.Empty;
        if (content.Length == 0)
            return Result<Guid>.FailResult("评论内容不能为空", 400);
        if (content.Length > 1000)
            return Result<Guid>.FailResult("评论内容不超过 1000 字", 400);

        if (ContentModeration.ContainsSensitiveWord(_options, content))
            return Result<Guid>.FailResult("内容包含不允许的词语", 400);

        var ip = ContentModeration.GetClientIp(_httpContextAccessor);
        if (!SubmissionRateLimiter.TryAcquire($"comment:{ip}:{_currentUser.Id}", _options.CommentPerMinute, TimeSpan.FromMinutes(1)))
            return Result<Guid>.FailResult("评论过于频繁，请稍后再试", 429);

        // 只能评论已发布文章：防对草稿/定时/已删除文章刷评论，也防不存在的 ArticleId 落孤儿数据
        var articleExists = await _articles.AsQueryable()
            .AnyAsync(a => a.Id == request.ArticleId
                && !a.IsDeleted
                && a.Status == ArticleStatus.Published, cancellationToken);
        if (!articleExists)
            return Result<Guid>.FailResult("文章不存在或未发布", 404);

        var encodedContent = ContentModeration.EncodePlainText(content);
        if (encodedContent.Length > 1000)
            return Result<Guid>.FailResult("评论内容过长", 400);

        var reviewerId = _currentUser.Id.ToString()!;
        var reviewerName = ContentModeration.EncodePlainText(_currentUser.UserName ?? "匿名用户");
        if (reviewerName.Length > 50)
            reviewerName = reviewerName[..50];

        var comment = new Comment(request.ArticleId, reviewerId, reviewerName, encodedContent);
        await _repository.AddAsync(comment, cancellationToken);
        var saved = await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        if (!saved)
            return Result<Guid>.FailResult("评论保存失败，请重试", 500);
        return Result<Guid>.SuccessResult(comment.Id, "评论已提交，待审核");
    }
}
