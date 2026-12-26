using MediatR;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.DDD.Core.Application.Common.Models;

namespace RiverLi.Blog.Services.Blog.Application.Features.Articles.Queries;

/// <summary>公开：站点统计汇总（口径见 BlogStatisticsDto 注释）。</summary>
public record GetBlogStatisticsQuery : IRequest<Result<BlogStatisticsDto>>;
