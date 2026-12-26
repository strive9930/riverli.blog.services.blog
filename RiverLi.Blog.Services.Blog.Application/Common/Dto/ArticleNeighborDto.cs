using System;

namespace RiverLi.Blog.Services.Blog.Application.Common.Dto;

/// <summary>邻篇最小字段（公开接口只暴露已发布文章的导航信息）。</summary>
public record ArticleNeighborDto(
    Guid Id,
    string Title,
    string Slug,
    string? CoverUrl,
    DateTime CreatedTime
);

/// <summary>
/// 上一篇/下一篇。语义：Previous=创建时间更早的一篇，Next=创建时间更新的一篇；
/// 无邻篇时对应字段为 null。
/// </summary>
public record ArticleNeighborsDto(
    ArticleNeighborDto? Previous,
    ArticleNeighborDto? Next
);
