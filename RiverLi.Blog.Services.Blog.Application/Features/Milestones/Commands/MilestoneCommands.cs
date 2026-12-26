using System;
using MediatR;
using RiverLi.DDD.Core.Application.Common.Models;

namespace RiverLi.Blog.Services.Blog.Application.Features.Milestones.Commands;

/// <summary>新增里程碑（后台）。JSON：date, title, description, imageUrl, sortOrder, isVisible。</summary>
public class CreateMilestoneCommand : IRequest<Result<Guid>>
{
    public DateTime Date { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsVisible { get; set; } = true;
}

/// <summary>修改里程碑（后台）。Id 可只放在路由中，请求体可不带。</summary>
public class UpdateMilestoneCommand : IRequest<Result>
{
    public Guid Id { get; set; }
    public DateTime Date { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsVisible { get; set; } = true;
}

public record DeleteMilestoneCommand(Guid Id) : IRequest<Result>;
