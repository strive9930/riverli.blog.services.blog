using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiverLi.Blog.Infrastructure.Shared.Controllers;
using RiverLi.Blog.Services.Blog.Application.Features.Articles.Queries;

namespace RiverLi.Blog.Services.Blog.Api.Controllers;

/// <summary>站点统计汇总（公开只读，口径见 BlogStatisticsDto）。</summary>
[ApiController]
[Route("api/blog/[controller]")]
public class StatisticsController : BaseApiController
{
    private readonly IMediator _mediator;

    public StatisticsController(IMediator mediator) => _mediator = mediator;

    /// <summary>公开：文章/分类/标签/评论总数、分类占比、按年归档。</summary>
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var result = await _mediator.Send(new GetBlogStatisticsQuery());
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }
}
