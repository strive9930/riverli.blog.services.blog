using System;
using System.Collections.Generic;

namespace RiverLi.Blog.Services.Blog.Application.Common.Dto;

/// <summary>鱼塘公开条目。JSON 字段（camelCase）：id, sourceName, sourceUrl, title, summary, link, publishedAt, group。</summary>
public record FishpondItemDto(
    Guid Id,
    string SourceName,
    string SourceUrl,
    string Title,
    string Summary,
    string Link,
    DateTime PublishedAt,
    string? Group
);

/// <summary>鱼塘刷新结果汇总（管理员手动刷新与内部定时刷新共用）。</summary>
public record FishpondRefreshResultDto(
    int SourceCount,
    int SuccessCount,
    int FailedCount,
    int FetchedCount,
    int AddedCount,
    int UpdatedCount,
    int RemovedCount,
    IReadOnlyList<string> Failures
);
