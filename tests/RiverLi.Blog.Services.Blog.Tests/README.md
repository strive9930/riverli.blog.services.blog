# Blog 服务自动化测试（起步）

xUnit 测试项目，覆盖核心安全纯逻辑，不依赖数据库/网络/真实密钥：

- `ArticleAccessPolicyTests`：草稿/定时文章可见性（匿名、读者、Admin、文章管理 perm、点赞等非管理 perm）
- `InternalSecretValidatorTests`：内部接口密钥校验（正确放行、无头/错头拒绝、配置缺失 fail-closed）
- `JwtClaimsPermissionCheckerTests`：JWT perm 匹配（Admin、占位符段、方法不匹配、读者评论例外）
- `ContentModerationTests`：HTML 转义、危险协议 URL 拒绝、敏感词、提交限流
- `ArticleDomainTests`：文章状态流转（默认草稿、定时校验、发布清定时）

文件上传校验位于 file 服务仓库（`FileSecurity`），跨仓 ProjectReference 会破坏单仓 CI，
故不在此引用；部署后由部署仓库 `scripts/permission-matrix-check.sh` 黑盒检查，
后续可在 file 仓库按同样方式新增 tests 项目。

## 本地运行

```bash
dotnet test tests/RiverLi.Blog.Services.Blog.Tests/RiverLi.Blog.Services.Blog.Tests.csproj
```

CI 见 `.github/workflows/ci.yml`（build 解决方案 + 运行本测试项目）。
