using RiverLi.Blog.Services.Blog.Domain.Aggregates;
using RiverLi.Blog.Services.Blog.Domain.Enum;
using Xunit;

namespace RiverLi.Blog.Services.Blog.Tests;

/// <summary>文章聚合状态流转：新建默认草稿、定时发布校验、发布清除定时时间。</summary>
public class ArticleDomainTests
{
    private static Article NewArticle() => new(
        title: "测试文章", slug: "test-article", content: "正文", summary: "摘要",
        coverUrl: null, categoryId: Guid.NewGuid(), authorId: "author-1", authorName: "作者");

    [Fact]
    public void NewArticle_DefaultsToDraft()
    {
        Assert.Equal(ArticleStatus.Draft, NewArticle().Status);
    }

    [Fact]
    public void SchedulePublish_InPast_Throws()
    {
        var article = NewArticle();
        Assert.Throws<ArgumentException>(() => article.SchedulePublish(DateTime.Now.AddMinutes(-1)));
        Assert.Equal(ArticleStatus.Draft, article.Status);
    }

    [Fact]
    public void Publish_ClearsScheduledTime()
    {
        var article = NewArticle();
        article.SchedulePublish(DateTime.Now.AddHours(1));
        Assert.Equal(ArticleStatus.Scheduled, article.Status);

        article.ChangeStatus(ArticleStatus.Published);
        Assert.Equal(ArticleStatus.Published, article.Status);
        Assert.Null(article.ScheduledPublishTime);
    }

    [Fact]
    public void CancelScheduledPublish_ReturnsToDraft()
    {
        var article = NewArticle();
        article.SchedulePublish(DateTime.Now.AddHours(1));
        article.CancelScheduledPublish();
        Assert.Equal(ArticleStatus.Draft, article.Status);
        Assert.Null(article.ScheduledPublishTime);
    }
}
