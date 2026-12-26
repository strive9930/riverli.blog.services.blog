using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.StaticPages.Commands;

public class CreateStaticPageHandler : IRequestHandler<CreateStaticPageCommand, Result<Guid>>
{
    private readonly IRepository<StaticPage, Guid> _repository;

    public CreateStaticPageHandler(IRepository<StaticPage, Guid> repository) => _repository = repository;

    public async Task<Result<Guid>> Handle(CreateStaticPageCommand request, CancellationToken cancellationToken)
    {
        var error = StaticPageInput.Validate(request.Slug, request.Title, request.Content,
            out var slug, out var title, out var content);
        if (error != null)
            return Result<Guid>.FailResult(error, 400);

        // slug 唯一（含软删除记录：同 slug 已删除则恢复该记录，避免唯一索引冲突）
        var existing = await _repository.AsQueryable()
            .FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);
        if (existing != null && !existing.IsDeleted)
            return Result<Guid>.FailResult("slug 已被占用", 409);
        if (existing != null)
        {
            existing.Update(slug, title, content, request.IsPublished, request.SortOrder);
            await _repository.UpdateAsync(existing, cancellationToken);
            await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
            return Result<Guid>.SuccessResult(existing.Id);
        }

        var page = new StaticPage(slug, title, content, request.IsPublished, request.SortOrder);
        await _repository.AddAsync(page, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result<Guid>.SuccessResult(page.Id);
    }
}

public class UpdateStaticPageHandler : IRequestHandler<UpdateStaticPageCommand, Result>
{
    private readonly IRepository<StaticPage, Guid> _repository;

    public UpdateStaticPageHandler(IRepository<StaticPage, Guid> repository) => _repository = repository;

    public async Task<Result> Handle(UpdateStaticPageCommand request, CancellationToken cancellationToken)
    {
        var page = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (page == null || page.IsDeleted)
            return Result.FailResult("静态页不存在", 404);

        var error = StaticPageInput.Validate(request.Slug, request.Title, request.Content,
            out var slug, out var title, out var content);
        if (error != null)
            return Result.FailResult(error, 400);

        var conflict = await _repository.AsQueryable()
            .AnyAsync(p => p.Slug == slug && p.Id != request.Id, cancellationToken);
        if (conflict)
            return Result.FailResult("slug 已被占用", 409);

        page.Update(slug, title, content, request.IsPublished, request.SortOrder);
        await _repository.UpdateAsync(page, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result.SuccessResult();
    }
}

public class DeleteStaticPageHandler : IRequestHandler<DeleteStaticPageCommand, Result>
{
    private readonly IRepository<StaticPage, Guid> _repository;

    public DeleteStaticPageHandler(IRepository<StaticPage, Guid> repository) => _repository = repository;

    public async Task<Result> Handle(DeleteStaticPageCommand request, CancellationToken cancellationToken)
    {
        var page = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (page == null || page.IsDeleted)
            return Result.FailResult("静态页不存在", 404);
        await _repository.DeleteAsync(page, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result.SuccessResult();
    }
}

internal static class StaticPageInput
{
    // 小写字母/数字/连字符，首尾须为字母或数字；admin 等保留字避免与后台路由段混淆
    private static readonly Regex SlugRegex = new(
        "^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    private static readonly string[] ReservedSlugs = { "admin", "page", "list", "api" };

    public static string? Validate(string? slugValue, string? titleValue, string? contentValue,
        out string slug, out string title, out string content)
    {
        slug = (slugValue ?? string.Empty).Trim().ToLowerInvariant();
        title = titleValue?.Trim() ?? string.Empty;
        content = contentValue ?? string.Empty;

        if (slug.Length is 0 or > 100 || !SlugRegex.IsMatch(slug))
            return "slug 须为 1-100 位小写字母、数字或连字符，且不以连字符开头/结尾";
        if (ReservedSlugs.Contains(slug))
            return "slug 为保留字，不可使用";
        if (title.Length is 0 or > 200)
            return "标题不能为空且不超过 200 字";
        if (content.Length > 200_000)
            return "内容不超过 200000 字";
        return null;
    }
}
