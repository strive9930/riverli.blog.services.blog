using System;

namespace RiverLi.Blog.Services.Blog.Application.Common.Dto;

/// <summary>相册。JSON 字段（camelCase）：id, title, description, coverUrl, sortOrder, isVisible, photoCount。</summary>
public record AlbumDto(
    Guid Id,
    string Title,
    string? Description,
    string? CoverUrl,
    int SortOrder,
    bool IsVisible,
    int PhotoCount
);

/// <summary>相册照片。JSON 字段（camelCase）：id, albumId, imageUrl, title, description, sortOrder。</summary>
public record AlbumPhotoDto(
    Guid Id,
    Guid AlbumId,
    string ImageUrl,
    string? Title,
    string? Description,
    int SortOrder
);
