using System;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiverLi.Blog.Infrastructure.Shared.Controllers;
using RiverLi.Blog.Services.Blog.Application.Features.StaticPages.Commands;
using RiverLi.Blog.Services.Blog.Application.Features.StaticPages.Queries;

namespace RiverLi.Blog.Services.Blog.Api.Controllers;

/// <summary>后台可配置静态页：公开按 slug 读取（仅已发布）+ 后台增删改查（需授权）。</summary>
[ApiController]
[Route("api/blog/static-page")]
public class StaticPageController : BaseApiController
{
    private readonly IMediator _mediator;

    public StaticPageController(IMediator mediator) => _mediator = mediator;

    /// <summary>公开：按 slug 获取已发布静态页</summary>
    [AllowAnonymous]
    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var result = await _mediator.Send(new GetStaticPageBySlugQuery(slug));
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>后台：静态页分页（含未发布）</summary>
    [Authorize]
    [HttpGet("admin/page")]
    public async Task<IActionResult> GetAdminPage(
        [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _mediator.Send(new GetStaticPageAdminPageQuery(pageIndex, pageSize));
        return result.Success ? Ok(result) : BadRequest(result.Message);
    }

    /// <summary>后台：按 id 获取静态页（含未发布）</summary>
    [Authorize]
    [HttpGet("admin/{id:guid}")]
    public async Task<IActionResult> GetAdminById(Guid id)
    {
        var result = await _mediator.Send(new GetStaticPageAdminByIdQuery(id));
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>新增静态页（需授权）</summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStaticPageCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>修改静态页（需授权，Id 以路由为准，请求体可不带）</summary>
    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateStaticPageCommand command)
    {
        if (command.Id != Guid.Empty && command.Id != id)
            return BadRequest("路由 ID 与请求体 ID 不一致");
        command.Id = id;
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>删除静态页（需授权，软删除）</summary>
    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _mediator.Send(new DeleteStaticPageCommand(id));
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }
}
