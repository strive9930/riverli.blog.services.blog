using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using RiverLi.Blog.Services.Blog.Application.Common;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Milestones.Commands;

public class CreateMilestoneHandler : IRequestHandler<CreateMilestoneCommand, Result<Guid>>
{
    private readonly IRepository<Milestone, Guid> _repository;

    public CreateMilestoneHandler(IRepository<Milestone, Guid> repository) => _repository = repository;

    public async Task<Result<Guid>> Handle(CreateMilestoneCommand request, CancellationToken cancellationToken)
    {
        var error = MilestoneInput.Validate(request.Date, request.Title, request.Description,
            request.ImageUrl, out var title, out var description, out var imageUrl);
        if (error != null)
            return Result<Guid>.FailResult(error, 400);

        var milestone = new Milestone(request.Date, title, description, imageUrl,
            request.SortOrder, request.IsVisible);
        await _repository.AddAsync(milestone, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result<Guid>.SuccessResult(milestone.Id);
    }
}

public class UpdateMilestoneHandler : IRequestHandler<UpdateMilestoneCommand, Result>
{
    private readonly IRepository<Milestone, Guid> _repository;

    public UpdateMilestoneHandler(IRepository<Milestone, Guid> repository) => _repository = repository;

    public async Task<Result> Handle(UpdateMilestoneCommand request, CancellationToken cancellationToken)
    {
        var milestone = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (milestone == null || milestone.IsDeleted)
            return Result.FailResult("里程碑不存在", 404);

        var error = MilestoneInput.Validate(request.Date, request.Title, request.Description,
            request.ImageUrl, out var title, out var description, out var imageUrl);
        if (error != null)
            return Result.FailResult(error, 400);

        milestone.Update(request.Date, title, description, imageUrl,
            request.SortOrder, request.IsVisible);
        await _repository.UpdateAsync(milestone, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result.SuccessResult();
    }
}

public class DeleteMilestoneHandler : IRequestHandler<DeleteMilestoneCommand, Result>
{
    private readonly IRepository<Milestone, Guid> _repository;

    public DeleteMilestoneHandler(IRepository<Milestone, Guid> repository) => _repository = repository;

    public async Task<Result> Handle(DeleteMilestoneCommand request, CancellationToken cancellationToken)
    {
        var milestone = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (milestone == null || milestone.IsDeleted)
            return Result.FailResult("里程碑不存在", 404);
        await _repository.DeleteAsync(milestone, cancellationToken);
        await _repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return Result.SuccessResult();
    }
}

internal static class MilestoneInput
{
    public static string? Validate(DateTime date, string? titleValue, string? descriptionValue,
        string? imageUrlValue, out string title, out string? description, out string? imageUrl)
    {
        title = titleValue?.Trim() ?? string.Empty;
        description = Phase3Input.TrimOrNull(descriptionValue);
        imageUrl = Phase3Input.NormalizeImageUrl(imageUrlValue, 1000, out var imageValid);

        if (date == default)
            return "日期不能为空";
        if (title.Length is 0 or > 100)
            return "标题不能为空且不超过 100 字";
        if (description is { Length: > 1000 })
            return "描述不超过 1000 字";
        if (!imageValid)
            return "图片地址须为 http/https 地址或站内相对路径";
        return null;
    }
}
