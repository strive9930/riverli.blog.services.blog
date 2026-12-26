using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using RiverLi.Blog.Infrastructure.Shared.Controllers;
using RiverLi.Blog.Services.Blog.Application.Features.Fishpond.Commands;

namespace RiverLi.Blog.Services.Blog.Api.Controllers;

/// <summary>
/// 内部接口 — 供 Quartz 定时 HTTP 任务刷新鱼塘。
/// [AllowAnonymous] 仅为绕过全局 JWT 权限过滤器；实际鉴权走
/// X-Internal-Secret 与 Internal:Secret 校验（fail-closed），与 InternalArticleController 一致。
/// Quartz 任务配置：JobType=HttpDispatchJob，RequestUrl=/api/blog/internal/fishpond/refresh，
/// HttpMethod=POST，Cron 建议每小时（如 0 5 * * * ?）；密钥由 Quartz 命名 HttpClient
/// 默认头注入，任务 Headers 中不要填写。
/// </summary>
[AllowAnonymous]
[ApiController]
[Route("api/blog/internal/fishpond")]
public class InternalFishpondController : BaseApiController
{
    private readonly IMediator _mediator;
    private readonly IConfiguration _configuration;

    public InternalFishpondController(IMediator mediator, IConfiguration configuration)
    {
        _mediator = mediator;
        _configuration = configuration;
    }

    /// <summary>定时刷新鱼塘（内部密钥校验）</summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        if (!InternalSecretValidator.IsAuthorized(Request, _configuration))
            return Unauthorized();

        var result = await _mediator.Send(new RefreshFishpondCommand());
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }
}
