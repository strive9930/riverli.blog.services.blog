using MediatR;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.DDD.Core.Application.Common.Models;

namespace RiverLi.Blog.Services.Blog.Application.Features.Fishpond.Commands;

/// <summary>刷新鱼塘：抓取全部已审核友链的 RSS 并 upsert。管理员手动与内部定时共用同一命令。</summary>
public record RefreshFishpondCommand : IRequest<Result<FishpondRefreshResultDto>>;
