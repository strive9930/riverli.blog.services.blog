using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiverLi.Blog.Infrastructure.Shared.Controllers;
using RiverLi.Blog.Services.Blog.Application.Features.Fishpond.Commands;
using RiverLi.Blog.Services.Blog.Application.Features.Fishpond.Queries;

namespace RiverLi.Blog.Services.Blog.Api.Controllers;

/// <summary>鱼塘：已审核友链 RSS 文章聚合。公开分页 + 管理员手动刷新。</summary>
[ApiController]
[Route("api/blog/fishpond")]
public class FishpondController : BaseApiController
{
    private readonly IMediator _mediator;

    public FishpondController(IMediator mediator) => _mediator = mediator;

    /// <summary>公开：鱼塘分页（group 为友链分组名，可选）</summary>
    [AllowAnonymous]
    [HttpGet("page")]
    public async Task<IActionResult> GetPage(
        [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 20, [FromQuery] string? group = null)
    {
        var result = await _mediator.Send(new GetFishpondPageQuery(pageIndex, pageSize, group));
        return result.Success ? Ok(result) : BadRequest(result.Message);
    }

    /// <summary>管理员手动刷新鱼塘（需授权）</summary>
    [Authorize]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        var result = await _mediator.Send(new RefreshFishpondCommand());
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }
}
