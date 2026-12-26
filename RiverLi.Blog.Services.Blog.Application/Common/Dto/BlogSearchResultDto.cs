using RiverLi.DDD.Core.Application.Common.Models;

namespace RiverLi.Blog.Services.Blog.Application.Common.Dto;

/// <summary>
/// 站内搜索结果（文章+动态分组，供搜索面板与搜索页共用）。
/// 两组共用同一 pageIndex/pageSize；type=article 时 Records 为空分页，反之亦然。
/// </summary>
public record BlogSearchResultDto(
    string Keyword,
    PagedResult<ArticleDto> Articles,
    PagedResult<RecordDto> Records
);
