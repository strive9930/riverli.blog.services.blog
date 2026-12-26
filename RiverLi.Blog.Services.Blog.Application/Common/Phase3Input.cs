using System;
using System.Linq;

namespace RiverLi.Blog.Services.Blog.Application.Common;

/// <summary>
/// 三期后台录入字段的公共校验：图片地址只接受 http/https 绝对地址或站内相对路径
/// （file 服务可能返回 /uploads/... 一类相对地址）；拒绝协议相对 //、反斜杠与空白。
/// 管理员录入的纯文本只做去空白与长度校验、不转义（前端按文本插值渲染即安全），
/// 与访客提交（ContentModeration 转义入库）的口径不同，勿混用。
/// </summary>
public static class Phase3Input
{
    public static string? TrimOrNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>校验并规范化图片 URL；空值返回 null（调用方区分必填与可选），非法返回 null 且 valid=false。</summary>
    public static string? NormalizeImageUrl(string? value, int maxLength, out bool valid)
    {
        valid = true;
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength || trimmed.Any(char.IsWhiteSpace) || trimmed.Contains('\\'))
        {
            valid = false;
            return null;
        }
        // 站内相对路径：单个 / 开头（// 为协议相对地址，拒绝）
        if (trimmed.StartsWith("/", StringComparison.Ordinal))
        {
            if (trimmed.StartsWith("//", StringComparison.Ordinal))
            {
                valid = false;
                return null;
            }
            return trimmed;
        }
        var normalized = ContentModeration.NormalizeHttpUrl(trimmed, maxLength);
        if (normalized == null)
            valid = false;
        return normalized;
    }
}
