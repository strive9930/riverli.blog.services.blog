using System;

namespace RiverLi.Blog.Services.Blog.Application.Common.Dto;

/// <summary>里程碑。JSON 字段（camelCase）：id, date, title, description, imageUrl, sortOrder, isVisible。</summary>
public record MilestoneDto(
    Guid Id,
    DateTime Date,
    string Title,
    string? Description,
    string? ImageUrl,
    int SortOrder,
    bool IsVisible
);
