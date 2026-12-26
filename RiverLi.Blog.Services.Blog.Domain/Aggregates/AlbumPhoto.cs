using System;
using RiverLi.DDD.Core.Domain.Common;

namespace RiverLi.Blog.Services.Blog.Domain.Aggregates;

/// <summary>相册照片。ImageUrl 走现有 file 服务上传链路取得，本服务只存 URL，不存文件。</summary>
public class AlbumPhoto : BaseEntity<Guid>, IAggregateRoot
{
    public Guid AlbumId { get; private set; }
    public string ImageUrl { get; private set; }
    public string? Title { get; private set; }
    public string? Description { get; private set; }
    public int SortOrder { get; private set; }

    private AlbumPhoto() { }

    public AlbumPhoto(Guid albumId, string imageUrl, string? title, string? description, int sortOrder)
    {
        Id = Guid.NewGuid();
        AlbumId = albumId;
        ImageUrl = imageUrl;
        Title = title;
        Description = description;
        SortOrder = sortOrder;
    }

    public void Update(Guid albumId, string imageUrl, string? title, string? description, int sortOrder)
    {
        AlbumId = albumId;
        ImageUrl = imageUrl;
        Title = title;
        Description = description;
        SortOrder = sortOrder;
        UpdateModifyTime();
    }
}
