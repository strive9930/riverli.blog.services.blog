using System;
using System.Collections.Generic;

namespace RiverLi.Blog.Services.Blog.Application.Common.Dto;

/// <summary>分类文章数与占比（Percentage 为 0-100，保留两位小数）。</summary>
public record CategoryStatDto(
    Guid CategoryId,
    string Name,
    string Slug,
    int ArticleCount,
    double Percentage
);

/// <summary>按年归档计数（年份按文章 CreateTime 的 UTC 年）。</summary>
public record YearArchiveDto(
    int Year,
    int ArticleCount
);

/// <summary>
/// 站点统计汇总。统一口径（公开只读）：
/// ArticleCount=已发布且未删除文章；CategoryCount/TagCount=未删除分类/标签总数（含空分类/标签）；
/// CommentCount=已审核、未删除、且所属文章已发布的评论；
/// Categories 含全部未删除分类（无文章时计数 0、占比 0），按文章数降序；
/// Archives 仅含已发布文章，按年降序。
/// </summary>
public record BlogStatisticsDto(
    int ArticleCount,
    int CategoryCount,
    int TagCount,
    int CommentCount,
    List<CategoryStatDto> Categories,
    List<YearArchiveDto> Archives
);
