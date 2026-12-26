using System;
using MediatR;
using RiverLi.DDD.Core.Application.Common.Models;

namespace RiverLi.Blog.Services.Blog.Application.Features.Albums.Commands;

/// <summary>新增相册（后台）。JSON：title（或 name）, description, coverUrl, sortOrder, isVisible。</summary>
public class CreateAlbumCommand : IRequest<Result<Guid>>
{
    public string? Title { get; set; }
    /// <summary>title 的别名，二者填一即可。</summary>
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? CoverUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsVisible { get; set; } = true;
}

/// <summary>修改相册（后台）。Id 可只放在路由中，请求体可不带。</summary>
public class UpdateAlbumCommand : IRequest<Result>
{
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? CoverUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsVisible { get; set; } = true;
}

public record DeleteAlbumCommand(Guid Id) : IRequest<Result>;

/// <summary>新增相册照片（后台）。imageUrl 为 file 服务上传后返回的地址，本服务只存 URL。</summary>
public class CreateAlbumPhotoCommand : IRequest<Result<Guid>>
{
    public Guid AlbumId { get; set; }
    public string? ImageUrl { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>修改相册照片（后台，可改 AlbumId 移动到其他相册）。Id 可只放在路由中。</summary>
public class UpdateAlbumPhotoCommand : IRequest<Result>
{
    public Guid Id { get; set; }
    public Guid AlbumId { get; set; }
    public string? ImageUrl { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
}

public record DeleteAlbumPhotoCommand(Guid Id) : IRequest<Result>;
