using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiverLi.Blog.Infrastructure.Shared.Controllers;
using RiverLi.Blog.Services.Blog.Application.Features.Articles.Queries;

namespace RiverLi.Blog.Services.Blog.Api.Controllers;

/// <summary>站内搜索（公开只读，仅已发布文章与公开动态）。</summary>
[ApiController]
[Route("api/blog/[controller]")]
public class SearchController : BaseApiController
{
    private readonly IMediator _mediator;

    public SearchController(IMediator mediator) => _mediator = mediator;

    /// <summary>公开：keyword 必填（空拒绝）；type=all/article/record；pageSize 上限 50。</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string? keyword,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? type = null)
    {
        var result = await _mediator.Send(new GetBlogSearchQuery(keyword, pageIndex, pageSize, type));
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }
}
