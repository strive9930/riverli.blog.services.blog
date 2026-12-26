using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace RiverLi.Blog.Services.Blog.Api;

/// <summary>
/// 内部接口密钥校验（供 Quartz 回调）：请求头 X-Internal-Secret 须与配置
/// Internal:Secret（环境变量 Internal__Secret）一致；配置缺失时 fail-closed 一律拒绝。
/// 两侧先 SHA-256 再恒定时间比较，避免长度差异泄露。InternalArticle/Fishpond 共用。
/// </summary>
public static class InternalSecretValidator
{
    public static bool IsAuthorized(HttpRequest request, IConfiguration configuration)
    {
        var expectedSecret = configuration["Internal:Secret"];
        if (string.IsNullOrWhiteSpace(expectedSecret))
            return false;

        if (!request.Headers.TryGetValue("X-Internal-Secret", out var providedValues))
            return false;
        var providedSecret = providedValues.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(providedSecret))
            return false;

        var expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expectedSecret));
        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedSecret));
        return CryptographicOperations.FixedTimeEquals(expectedHash, providedHash);
    }
}
