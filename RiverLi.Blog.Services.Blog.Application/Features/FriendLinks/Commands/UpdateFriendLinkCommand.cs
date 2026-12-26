using System;
using MediatR;
using RiverLi.DDD.Core.Application.Common.Models;

namespace RiverLi.Blog.Services.Blog.Application.Features.FriendLinks.Commands;

/// <summary>
/// 修改友链（后台）。Group 为分组名：null 表示不修改现有分组，空字符串表示清空分组。
/// </summary>
public class UpdateFriendLinkCommand : IRequest<Result>
{
    public Guid Id { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public string SiteDescription { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string Owner { get; set; } = string.Empty;
    public string? RssUrl { get; set; }
    public string? Group { get; set; }
}
