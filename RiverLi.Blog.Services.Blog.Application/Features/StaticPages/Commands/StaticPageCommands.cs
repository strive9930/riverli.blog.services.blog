using System;
using MediatR;
using RiverLi.DDD.Core.Application.Common.Models;

namespace RiverLi.Blog.Services.Blog.Application.Features.StaticPages.Commands;

/// <summary>新增静态页（后台）。JSON：slug, title, content, isPublished, sortOrder。</summary>
public class CreateStaticPageCommand : IRequest<Result<Guid>>
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>修改静态页（后台）。Id 可只放在路由中，请求体可不带。</summary>
public class UpdateStaticPageCommand : IRequest<Result>
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public int SortOrder { get; set; }
}

public record DeleteStaticPageCommand(Guid Id) : IRequest<Result>;
