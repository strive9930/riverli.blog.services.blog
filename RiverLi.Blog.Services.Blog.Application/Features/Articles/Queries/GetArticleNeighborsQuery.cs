using System;
using MediatR;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.DDD.Core.Application.Common.Models;

namespace RiverLi.Blog.Services.Blog.Application.Features.Articles.Queries;

/// <summary>公开：查询某已发布文章的上一篇（更早）/下一篇（更新）。</summary>
public record GetArticleNeighborsQuery(Guid Id) : IRequest<Result<ArticleNeighborsDto>>;
