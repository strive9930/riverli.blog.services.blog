using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using RiverLi.Blog.Services.Blog.Application.Features.Articles.Commands;
using RiverLi.Blog.Services.Blog.Application.Features.Articles.Queries;
using RiverLi.Blog.Services.Blog.Domain.Enum;
using RiverLi.Blog.Infrastructure.Shared.Controllers;

namespace RiverLi.Blog.Services.Blog.Api.Controllers;

/// <summary>
/// 内部接口 — 供 Quartz 调度服务回调。
/// [AllowAnonymous] 仅为绕过全局 JWT 权限过滤器；实际鉴权在本控制器内完成：
/// 请求头 X-Internal-Secret 须与配置 Internal:Secret（环境变量 Internal__Secret）
/// 恒定时间比较一致，配置缺失时 fail-closed 一律拒绝。
/// </summary>
[AllowAnonymous]
[ApiController]
[Route("api/blog/internal/article")]
public class InternalArticleController : BaseApiController
{
    private readonly IMediator _mediator;
    private readonly IConfiguration _configuration;

    public InternalArticleController(IMediator mediator, IConfiguration configuration)
    {
        _mediator = mediator;
        _configuration = configuration;
    }

    /// <summary>
    /// 发布所有到期的定时文章（由 Quartz Job 每分钟调用）
    /// </summary>
    [HttpPost("publish-scheduled")]
    public async Task<IActionResult> PublishScheduledArticles()
    {
        if (!InternalSecretValidator.IsAuthorized(Request, _configuration))
            return Unauthorized();

        var query = new GetScheduledArticlesQuery();
        var result = await _mediator.Send(query);

        if (!result.Success)
            return BadRequest(result.Message);

        var publishedCount = 0;
        foreach (var articleId in result.Data)
        {
            var changeResult = await _mediator.Send(
                new ChangeArticleStatusCommand(articleId, ArticleStatus.Published, true));
            if (changeResult.Success) publishedCount++;
        }

        return Ok(new { Succeeded = true, PublishedCount = publishedCount });
    }

}
