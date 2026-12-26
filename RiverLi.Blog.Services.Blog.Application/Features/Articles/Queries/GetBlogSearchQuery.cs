using MediatR;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.DDD.Core.Application.Common.Models;

namespace RiverLi.Blog.Services.Blog.Application.Features.Articles.Queries;

/// <summary>
/// 公开：站内搜索（文章标题/摘要/正文 + 公开动态内容模糊查）。
/// Type 取值：null/all=两组都查，article=仅文章，record=仅动态。
/// </summary>
public record GetBlogSearchQuery(
    string? Keyword,
    int PageIndex = 1,
    int PageSize = 10,
    string? Type = null
) : IRequest<Result<BlogSearchResultDto>>;
