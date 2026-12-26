using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RiverLi.Blog.Services.Blog.Domain.Aggregates;

namespace RiverLi.Blog.Services.Blog.Infrastructure.Configurations;

public class FishpondItemConfiguration : IEntityTypeConfiguration<FishpondItem>
{
    public void Configure(EntityTypeBuilder<FishpondItem> builder)
    {
        builder.ToTable("Blog_FishpondItems");

        builder.Property(x => x.SourceName).IsRequired().HasMaxLength(100);
        builder.Property(x => x.SourceUrl).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(300);
        builder.Property(x => x.Summary).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Link).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.LinkHash).IsRequired().HasMaxLength(64);
        builder.Property(x => x.GroupName).HasMaxLength(50);

        builder.HasIndex(x => x.LinkHash);
        builder.HasIndex(x => x.PublishedAt);
        builder.HasIndex(x => new { x.FriendLinkId, x.PublishedAt });
    }
}
