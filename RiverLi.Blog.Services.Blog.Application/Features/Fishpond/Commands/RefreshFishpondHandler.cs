using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RiverLi.Blog.Services.Blog.Application.Common.Dto;
using RiverLi.Blog.Services.Blog.Application.Interfaces;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.Blog.Services.Blog.Domain.Enum;
using RiverLi.DDD.Core.Application.Common.Models;
using RiverLi.DDD.Core.Domain.Repositories;

namespace RiverLi.Blog.Services.Blog.Application.Features.Fishpond.Commands;

/// <summary>
/// 鱼塘刷新：并发（上限 4）抓取已审核友链 RSS，单站失败跳过不影响整体；
/// 按 Link 的 SHA-256 去重 upsert（含恢复曾被清理的条目）；
/// 清理策略：每源保留最近 30 条、全站保留最近 1000 条，超出软删除。
/// 进程内信号量串行化刷新，避免手动与定时并发写同一批条目（单实例口径）。
/// </summary>
public class RefreshFishpondHandler : IRequestHandler<RefreshFishpondCommand, Result<FishpondRefreshResultDto>>
{
    private const int MaxConcurrentFetches = 4;
    private const int KeepPerSource = 30;
    private const int KeepTotal = 1000;

    private static readonly SemaphoreSlim RefreshGate = new(1, 1);

    private readonly IRepository<FriendLink, Guid> _friendLinkRepository;
    private readonly IRepository<FishpondItem, Guid> _itemRepository;
    private readonly IFishpondFeedFetcher _fetcher;
    private readonly ILogger<RefreshFishpondHandler> _logger;

    public RefreshFishpondHandler(
        IRepository<FriendLink, Guid> friendLinkRepository,
        IRepository<FishpondItem, Guid> itemRepository,
        IFishpondFeedFetcher fetcher,
        ILogger<RefreshFishpondHandler> logger)
    {
        _friendLinkRepository = friendLinkRepository;
        _itemRepository = itemRepository;
        _fetcher = fetcher;
        _logger = logger;
    }

    private sealed record SourceResult(
        FriendLink Link, IReadOnlyList<FishpondFeedEntry>? Entries, string? Error);

    public async Task<Result<FishpondRefreshResultDto>> Handle(
        RefreshFishpondCommand request, CancellationToken cancellationToken)
    {
        await RefreshGate.WaitAsync(cancellationToken);
        try
        {
            return await RefreshAsync(cancellationToken);
        }
        finally
        {
            RefreshGate.Release();
        }
    }

    private async Task<Result<FishpondRefreshResultDto>> RefreshAsync(CancellationToken cancellationToken)
    {
        var sources = await _friendLinkRepository.AsQueryable()
            .Where(f => !f.IsDeleted
                && f.Status == FriendLinkStatus.Approved
                && f.RssUrl != null && f.RssUrl != string.Empty)
            .ToListAsync(cancellationToken);

        using var fetchGate = new SemaphoreSlim(MaxConcurrentFetches, MaxConcurrentFetches);
        var fetchTasks = sources.Select(async link =>
        {
            await fetchGate.WaitAsync(cancellationToken);
            try
            {
                var entries = await _fetcher.FetchAsync(link.RssUrl!, cancellationToken);
                return new SourceResult(link, entries, null);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "鱼塘抓取失败，跳过站点 {SiteName}", link.SiteName);
                return new SourceResult(link, null, ex.Message);
            }
            finally
            {
                fetchGate.Release();
            }
        }).ToList();
        var results = await Task.WhenAll(fetchTasks);

        var failures = results
            .Where(r => r.Entries == null)
            .Select(r => $"{r.Link.SiteName}: {r.Error}")
            .ToList();

        // 载入全部条目（含软删除）按 LinkHash 建索引，支持 upsert 与恢复
        var existing = await _itemRepository.AsQueryable().ToListAsync(cancellationToken);
        var byHash = new Dictionary<string, FishpondItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in existing)
            byHash.TryAdd(item.LinkHash, item);

        var fetched = 0;
        var added = 0;
        var updated = 0;
        foreach (var result in results)
        {
            if (result.Entries == null)
                continue;
            foreach (var entry in result.Entries)
            {
                fetched++;
                var hash = ComputeLinkHash(entry.Link);
                if (byHash.TryGetValue(hash, out var item))
                {
                    item.UpdateFromFeed(result.Link.Id, result.Link.SiteName, result.Link.Url,
                        entry.Title, entry.Summary, entry.Link, entry.PublishedAt, result.Link.GroupName);
                    updated++;
                }
                else
                {
                    item = new FishpondItem(result.Link.Id, result.Link.SiteName, result.Link.Url,
                        entry.Title, entry.Summary, entry.Link, hash, entry.PublishedAt,
                        result.Link.GroupName);
                    await _itemRepository.AddAsync(item, cancellationToken);
                    byHash[hash] = item;
                    existing.Add(item);
                    added++;
                }
            }
        }

        var removed = Cleanup(existing);
        await _itemRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        var dto = new FishpondRefreshResultDto(
            sources.Count,
            results.Count(r => r.Entries != null),
            failures.Count,
            fetched, added, updated, removed, failures);
        return Result<FishpondRefreshResultDto>.SuccessResult(dto, "鱼塘刷新完成");
    }

    /// <summary>每源保留最近 KeepPerSource 条、全站保留最近 KeepTotal 条，其余软删除，返回删除数。</summary>
    private static int Cleanup(List<FishpondItem> all)
    {
        var alive = all.Where(i => !i.IsDeleted).ToList();
        var keep = new HashSet<Guid>();
        foreach (var group in alive.GroupBy(i => i.FriendLinkId))
        {
            foreach (var item in group
                .OrderByDescending(i => i.PublishedAt)
                .ThenByDescending(i => i.CreateTime)
                .Take(KeepPerSource))
                keep.Add(item.Id);
        }
        var globalKeep = alive
            .Where(i => keep.Contains(i.Id))
            .OrderByDescending(i => i.PublishedAt)
            .ThenByDescending(i => i.CreateTime)
            .Take(KeepTotal)
            .Select(i => i.Id)
            .ToHashSet();

        var removed = 0;
        foreach (var item in alive)
        {
            if (globalKeep.Contains(item.Id))
                continue;
            item.MarkAsDeleted();
            removed++;
        }
        return removed;
    }

    private static string ComputeLinkHash(string link)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(link.Trim()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
