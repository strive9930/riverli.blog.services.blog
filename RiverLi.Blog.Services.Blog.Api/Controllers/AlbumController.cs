using System;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RiverLi.Blog.Infrastructure.Shared.Controllers;
using RiverLi.Blog.Services.Blog.Application.Features.Albums.Commands;
using RiverLi.Blog.Services.Blog.Application.Features.Albums.Queries;

namespace RiverLi.Blog.Services.Blog.Api.Controllers;

/// <summary>
/// 站内相册：公开列表/照片（仅显示相册）+ 后台相册与照片增删改（需授权）。
/// 图片先经现有 file 服务上传取得 URL，再以 coverUrl/imageUrl 写入本服务。
/// </summary>
[ApiController]
[Route("api/blog/album")]
public class AlbumController : BaseApiController
{
    private readonly IMediator _mediator;

    public AlbumController(IMediator mediator) => _mediator = mediator;

    /// <summary>公开：相册列表（含 coverUrl、photoCount）</summary>
    [AllowAnonymous]
    [HttpGet("list")]
    public async Task<IActionResult> GetList()
    {
        var result = await _mediator.Send(new GetAlbumListQuery());
        return result.Success ? Ok(result) : BadRequest(result.Message);
    }

    /// <summary>公开：相册照片列表</summary>
    [AllowAnonymous]
    [HttpGet("{id:guid}/photos")]
    public async Task<IActionResult> GetPhotos(Guid id)
    {
        var result = await _mediator.Send(new GetAlbumPhotosQuery(id));
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>后台：相册分页（含隐藏）</summary>
    [Authorize]
    [HttpGet("admin/page")]
    public async Task<IActionResult> GetAdminPage(
        [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _mediator.Send(new GetAlbumAdminPageQuery(pageIndex, pageSize));
        return result.Success ? Ok(result) : BadRequest(result.Message);
    }

    /// <summary>后台：相册照片列表（含隐藏相册）</summary>
    [Authorize]
    [HttpGet("admin/{id:guid}/photos")]
    public async Task<IActionResult> GetAdminPhotos(Guid id)
    {
        var result = await _mediator.Send(new GetAlbumAdminPhotosQuery(id));
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>新增相册（需授权）</summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAlbumCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>修改相册（需授权，Id 以路由为准，请求体可不带）</summary>
    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAlbumCommand command)
    {
        if (command.Id != Guid.Empty && command.Id != id)
            return BadRequest("路由 ID 与请求体 ID 不一致");
        command.Id = id;
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>删除相册（需授权，软删除且其照片一并软删除）</summary>
    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _mediator.Send(new DeleteAlbumCommand(id));
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>新增照片（需授权）</summary>
    [Authorize]
    [HttpPost("photo")]
    public async Task<IActionResult> CreatePhoto([FromBody] CreateAlbumPhotoCommand command)
    {
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>修改照片（需授权，Id 以路由为准，请求体可不带）</summary>
    [Authorize]
    [HttpPut("photo/{id:guid}")]
    public async Task<IActionResult> UpdatePhoto(Guid id, [FromBody] UpdateAlbumPhotoCommand command)
    {
        if (command.Id != Guid.Empty && command.Id != id)
            return BadRequest("路由 ID 与请求体 ID 不一致");
        command.Id = id;
        var result = await _mediator.Send(command);
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }

    /// <summary>删除照片（需授权，软删除）</summary>
    [Authorize]
    [HttpDelete("photo/{id:guid}")]
    public async Task<IActionResult> DeletePhoto(Guid id)
    {
        var result = await _mediator.Send(new DeleteAlbumPhotoCommand(id));
        return result.Success ? Ok(result) : StatusCode(result.Code, result.Message);
    }
}
