using System;

namespace RiverLi.Blog.Services.Blog.Application.Common.Dto;

/// <summary>静态页。JSON 字段（camelCase）：id, slug, title, content, isPublished, sortOrder, updatedAt。</summary>
public record StaticPageDto(
    Guid Id,
    string Slug,
    string Title,
    string Content,
    bool IsPublished,
    int SortOrder,
    DateTime UpdatedAt
);
