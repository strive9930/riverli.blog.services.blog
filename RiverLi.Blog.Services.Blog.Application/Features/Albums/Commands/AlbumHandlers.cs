using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RiverLi.Blog.Services.Blog.Application.Common;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Albums.Commands;

public class CreateAlbumHandler : IRequestHandler<CreateAlbumCommand, Result<Guid>>
{
    private readonly IRepository<Album, Guid> _repository;

    public CreateAlbumHandler(IRepository<Album, Guid> repository) => _repository = repository;

    public async Task<Result<Guid>> Handle(CreateAlbumCommand request, CancellationToken cancellationToken)
    {
        var error = AlbumInput.ValidateAlbum(request.Title, request.Name, request.Description,
            request.CoverUrl, out var title, out var description, out var coverUrl);
        if (error != null)
            return Result<Guid>.FailResult(error, 400);

        var album = new Album(title, description, coverUrl, request.SortOrder, request.IsVisible);
        await _repository.AddAsync(album, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result<Guid>.SuccessResult(album.Id);
    }
}

public class UpdateAlbumHandler : IRequestHandler<UpdateAlbumCommand, Result>
{
    private readonly IRepository<Album, Guid> _repository;

    public UpdateAlbumHandler(IRepository<Album, Guid> repository) => _repository = repository;

    public async Task<Result> Handle(UpdateAlbumCommand request, CancellationToken cancellationToken)
    {
        var album = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (album == null || album.IsDeleted)
            return Result.FailResult("相册不存在", 404);

        var error = AlbumInput.ValidateAlbum(request.Title, request.Name, request.Description,
            request.CoverUrl, out var title, out var description, out var coverUrl);
        if (error != null)
            return Result.FailResult(error, 400);

        album.Update(title, description, coverUrl, request.SortOrder, request.IsVisible);
        await _repository.UpdateAsync(album, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result.SuccessResult();
    }
}

public class DeleteAlbumHandler : IRequestHandler<DeleteAlbumCommand, Result>
{
    private readonly IRepository<Album, Guid> _albumRepository;
    private readonly IRepository<AlbumPhoto, Guid> _photoRepository;

    public DeleteAlbumHandler(
        IRepository<Album, Guid> albumRepository,
        IRepository<AlbumPhoto, Guid> photoRepository)
    {
        _albumRepository = albumRepository;
        _photoRepository = photoRepository;
    }

    public async Task<Result> Handle(DeleteAlbumCommand request, CancellationToken cancellationToken)
    {
        var album = await _albumRepository.GetByIdAsync(request.Id, cancellationToken);
        if (album == null || album.IsDeleted)
            return Result.FailResult("相册不存在", 404);

        // 相册软删除时其照片一并软删除（不删 file 服务中的原文件）
        var photos = await _photoRepository.AsQueryable()
            .Where(p => p.AlbumId == request.Id && !p.IsDeleted)
            .ToListAsync(cancellationToken);
        foreach (var photo in photos)
            await _photoRepository.DeleteAsync(photo, cancellationToken);

        await _albumRepository.DeleteAsync(album, cancellationToken);
        await _albumRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result.SuccessResult();
    }
}

public class CreateAlbumPhotoHandler : IRequestHandler<CreateAlbumPhotoCommand, Result<Guid>>
{
    private readonly IRepository<Album, Guid> _albumRepository;
    private readonly IRepository<AlbumPhoto, Guid> _photoRepository;

    public CreateAlbumPhotoHandler(
        IRepository<Album, Guid> albumRepository,
        IRepository<AlbumPhoto, Guid> photoRepository)
    {
        _albumRepository = albumRepository;
        _photoRepository = photoRepository;
    }

    public async Task<Result<Guid>> Handle(CreateAlbumPhotoCommand request, CancellationToken cancellationToken)
    {
        var album = await _albumRepository.GetByIdAsync(request.AlbumId, cancellationToken);
        if (album == null || album.IsDeleted)
            return Result<Guid>.FailResult("相册不存在", 404);

        var error = AlbumInput.ValidatePhoto(request.ImageUrl, request.Title, request.Description,
            out var imageUrl, out var title, out var description);
        if (error != null)
            return Result<Guid>.FailResult(error, 400);

        var photo = new AlbumPhoto(request.AlbumId, imageUrl, title, description, request.SortOrder);
        await _photoRepository.AddAsync(photo, cancellationToken);
        await _photoRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result<Guid>.SuccessResult(photo.Id);
    }
}

public class UpdateAlbumPhotoHandler : IRequestHandler<UpdateAlbumPhotoCommand, Result>
{
    private readonly IRepository<Album, Guid> _albumRepository;
    private readonly IRepository<AlbumPhoto, Guid> _photoRepository;

    public UpdateAlbumPhotoHandler(
        IRepository<Album, Guid> albumRepository,
        IRepository<AlbumPhoto, Guid> photoRepository)
    {
        _albumRepository = albumRepository;
        _photoRepository = photoRepository;
    }

    public async Task<Result> Handle(UpdateAlbumPhotoCommand request, CancellationToken cancellationToken)
    {
        var photo = await _photoRepository.GetByIdAsync(request.Id, cancellationToken);
        if (photo == null || photo.IsDeleted)
            return Result.FailResult("照片不存在", 404);

        var albumId = request.AlbumId == Guid.Empty ? photo.AlbumId : request.AlbumId;
        var album = await _albumRepository.GetByIdAsync(albumId, cancellationToken);
        if (album == null || album.IsDeleted)
            return Result.FailResult("相册不存在", 404);

        var error = AlbumInput.ValidatePhoto(request.ImageUrl, request.Title, request.Description,
            out var imageUrl, out var title, out var description);
        if (error != null)
            return Result.FailResult(error, 400);

        photo.Update(albumId, imageUrl, title, description, request.SortOrder);
        await _photoRepository.UpdateAsync(photo, cancellationToken);
        await _photoRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result.SuccessResult();
    }
}

public class DeleteAlbumPhotoHandler : IRequestHandler<DeleteAlbumPhotoCommand, Result>
{
    private readonly IRepository<AlbumPhoto, Guid> _repository;

    public DeleteAlbumPhotoHandler(IRepository<AlbumPhoto, Guid> repository) => _repository = repository;

    public async Task<Result> Handle(DeleteAlbumPhotoCommand request, CancellationToken cancellationToken)
    {
        var photo = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (photo == null || photo.IsDeleted)
            return Result.FailResult("照片不存在", 404);
        await _repository.DeleteAsync(photo, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result.SuccessResult();
    }
}

internal static class AlbumInput
{
    public static string? ValidateAlbum(string? titleValue, string? nameValue,
        string? descriptionValue, string? coverUrlValue,
        out string title, out string? description, out string? coverUrl)
    {
        title = (string.IsNullOrWhiteSpace(titleValue) ? nameValue : titleValue)?.Trim() ?? string.Empty;
        description = Phase3Input.TrimOrNull(descriptionValue);
        coverUrl = Phase3Input.NormalizeImageUrl(coverUrlValue, 1000, out var coverValid);

        if (title.Length is 0 or > 100)
            return "相册标题不能为空且不超过 100 字";
        if (description is { Length: > 500 })
            return "相册描述不超过 500 字";
        if (!coverValid)
            return "封面地址须为 http/https 地址或站内相对路径";
        return null;
    }

    public static string? ValidatePhoto(string? imageUrlValue, string? titleValue,
        string? descriptionValue, out string imageUrl, out string? title, out string? description)
    {
        var normalized = Phase3Input.NormalizeImageUrl(imageUrlValue, 1000, out var imageValid);
        imageUrl = normalized ?? string.Empty;
        title = Phase3Input.TrimOrNull(titleValue);
        description = Phase3Input.TrimOrNull(descriptionValue);

        if (!imageValid || normalized == null)
            return "图片地址不能为空，且须为 http/https 地址或站内相对路径";
        if (title is { Length: > 200 })
            return "照片标题不超过 200 字";
        if (description is { Length: > 500 })
            return "照片描述不超过 500 字";
        return null;
    }
}
