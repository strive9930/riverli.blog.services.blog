using System;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiverLi.Blog.Infrastructure.Shared.Controllers;
using RiverLi.Blog.Services.Blog.Application.Features.Milestones.Commands;
using RiverLi.Blog.Services.Blog.Application.Features.Milestones.Queries;

namespace RiverLi.Blog.Services.Blog.Api.Controllers;

/// <summary>里程碑时间轴：公开列表（仅显示）+ 后台分页/增删改（需授权）。</summary>
[ApiController]
[Route("api/blog/milestone")]
public class MilestoneController : BaseApiController
{
    private readonly IMediator _mediator;

    public MilestoneController(IMediator mediator) => _mediator = mediator;

    /// <summary>公开：里程碑列表</summary>
    [AllowAnonymous]
    [HttpGet("list")]
    public async Task<IActionResult> GetList()
    {
        var result = await _mediator.Send(new GetMilestoneListQuery());
        return result.Success ? Ok(result) : BadRequest(result.Message);
    }

    /// <summary>后台：里程碑分页（含隐藏）</summary>
    [Authorize]
    [HttpGet("admin/page")]
    public async Task<IActionResult> GetAdminPage(
        [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _mediator.Send(new GetMilestoneAdminPageQuery(pageIndex, pageSize));
        return result.Success ? Ok(result) : BadRequest(result.Message);
    }

    /// <summary>新增里程碑（需授权）</summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMilestoneCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>修改里程碑（需授权，Id 以路由为准，请求体可不带）</summary>
    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMilestoneCommand command)
    {
        if (command.Id != Guid.Empty && command.Id != id)
            return BadRequest("路由 ID 与请求体 ID 不一致");
        command.Id = id;
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>删除里程碑（需授权，软删除）</summary>
    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _mediator.Send(new DeleteMilestoneCommand(id));
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }
}
