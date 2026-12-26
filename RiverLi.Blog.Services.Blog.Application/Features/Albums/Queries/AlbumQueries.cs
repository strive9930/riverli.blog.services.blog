using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Albums.Queries;

/// <summary>公开相册列表（仅显示项，含 coverUrl 与 photoCount）。</summary>
public record GetAlbumListQuery : IRequest<Result<List<AlbumDto>>>;

/// <summary>公开相册照片列表（相册隐藏/不存在时 404）。</summary>
public record GetAlbumPhotosQuery(Guid AlbumId) : IRequest<Result<List<AlbumPhotoDto>>>;

/// <summary>后台相册分页（含隐藏项）。</summary>
public record GetAlbumAdminPageQuery(int PageIndex = 1, int PageSize = 20)
    : IRequest<PagedResult<AlbumDto>>;

/// <summary>后台相册照片列表（含隐藏相册的照片，供后台编辑）。</summary>
public record GetAlbumAdminPhotosQuery(Guid AlbumId) : IRequest<Result<List<AlbumPhotoDto>>>;

public class GetAlbumListHandler : IRequestHandler<GetAlbumListQuery, Result<List<AlbumDto>>>
{
    private readonly IRepository<Album, Guid> _albumRepository;
    private readonly IRepository<AlbumPhoto, Guid> _photoRepository;

    public GetAlbumListHandler(
        IRepository<Album, Guid> albumRepository,
        IRepository<AlbumPhoto, Guid> photoRepository)
    {
        _albumRepository = albumRepository;
        _photoRepository = photoRepository;
    }

    public async Task<Result<List<AlbumDto>>> Handle(
        GetAlbumListQuery request, CancellationToken cancellationToken)
    {
        var items = await _albumRepository.AsQueryable()
            .Where(a => !a.IsDeleted && a.IsVisible)
            .OrderBy(a => a.SortOrder)
            .ThenByDescending(a => a.CreateTime)
            .Select(a => new AlbumDto(a.Id, a.Title, a.Description, a.CoverUrl,
                a.SortOrder, a.IsVisible,
                _photoRepository.AsQueryable().Count(p => p.AlbumId == a.Id && !p.IsDeleted)))
            .ToListAsync(cancellationToken);
        return Result<List<AlbumDto>>.SuccessResult(items);
    }
}

public class GetAlbumPhotosHandler : IRequestHandler<GetAlbumPhotosQuery, Result<List<AlbumPhotoDto>>>
{
    private readonly IRepository<Album, Guid> _albumRepository;
    private readonly IRepository<AlbumPhoto, Guid> _photoRepository;

    public GetAlbumPhotosHandler(
        IRepository<Album, Guid> albumRepository,
        IRepository<AlbumPhoto, Guid> photoRepository)
    {
        _albumRepository = albumRepository;
        _photoRepository = photoRepository;
    }

    public async Task<Result<List<AlbumPhotoDto>>> Handle(
        GetAlbumPhotosQuery request, CancellationToken cancellationToken)
    {
        var albumVisible = await _albumRepository.AsQueryable()
            .AnyAsync(a => a.Id == request.AlbumId && !a.IsDeleted && a.IsVisible, cancellationToken);
        if (!albumVisible)
            return Result<List<AlbumPhotoDto>>.FailResult("相册不存在", 404);

        var items = await AlbumPhotoQuery.ListAsync(_photoRepository, request.AlbumId, cancellationToken);
        return Result<List<AlbumPhotoDto>>.SuccessResult(items);
    }
}

public class GetAlbumAdminPageHandler : IRequestHandler<GetAlbumAdminPageQuery, PagedResult<AlbumDto>>
{
    private readonly IRepository<Album, Guid> _albumRepository;
    private readonly IRepository<AlbumPhoto, Guid> _photoRepository;

    public GetAlbumAdminPageHandler(
        IRepository<Album, Guid> albumRepository,
        IRepository<AlbumPhoto, Guid> photoRepository)
    {
        _albumRepository = albumRepository;
        _photoRepository = photoRepository;
    }

    public async Task<PagedResult<AlbumDto>> Handle(
        GetAlbumAdminPageQuery request, CancellationToken cancellationToken)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var query = _albumRepository.AsQueryable().Where(a => !a.IsDeleted);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(a => a.SortOrder)
            .ThenByDescending(a => a.CreateTime)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AlbumDto(a.Id, a.Title, a.Description, a.CoverUrl,
                a.SortOrder, a.IsVisible,
                _photoRepository.AsQueryable().Count(p => p.AlbumId == a.Id && !p.IsDeleted)))
            .ToListAsync(cancellationToken);
        return PagedResult<AlbumDto>.SuccessResult(items, totalCount, pageIndex, pageSize);
    }
}

public class GetAlbumAdminPhotosHandler
    : IRequestHandler<GetAlbumAdminPhotosQuery, Result<List<AlbumPhotoDto>>>
{
    private readonly IRepository<Album, Guid> _albumRepository;
    private readonly IRepository<AlbumPhoto, Guid> _photoRepository;

    public GetAlbumAdminPhotosHandler(
        IRepository<Album, Guid> albumRepository,
        IRepository<AlbumPhoto, Guid> photoRepository)
    {
        _albumRepository = albumRepository;
        _photoRepository = photoRepository;
    }

    public async Task<Result<List<AlbumPhotoDto>>> Handle(
        GetAlbumAdminPhotosQuery request, CancellationToken cancellationToken)
    {
        var albumExists = await _albumRepository.AsQueryable()
            .AnyAsync(a => a.Id == request.AlbumId && !a.IsDeleted, cancellationToken);
        if (!albumExists)
            return Result<List<AlbumPhotoDto>>.FailResult("相册不存在", 404);

        var items = await AlbumPhotoQuery.ListAsync(_photoRepository, request.AlbumId, cancellationToken);
        return Result<List<AlbumPhotoDto>>.SuccessResult(items);
    }
}

internal static class AlbumPhotoQuery
{
    public static Task<List<AlbumPhotoDto>> ListAsync(
        IRepository<AlbumPhoto, Guid> repository, Guid albumId, CancellationToken cancellationToken)
        => repository.AsQueryable()
            .Where(p => p.AlbumId == albumId && !p.IsDeleted)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.CreateTime)
            .Select(p => new AlbumPhotoDto(p.Id, p.AlbumId, p.ImageUrl,
                p.Title, p.Description, p.SortOrder))
            .ToListAsync(cancellationToken);
}
