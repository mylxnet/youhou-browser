using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace YouhouApp.Services
{
    public sealed class ParsedScript
    {
        public string Name { get; set; }
        public string Version { get; set; }
        public List<string> Matches { get; set; }
        public string RunAt { get; set; }
        public List<string> Grants { get; set; }
        public List<string> Requires { get; set; }
        public string Sha256 { get; set; }
        public string File { get; set; }
        public int Size { get; set; }
        public string SourceFile { get; set; }
    }

    public sealed class ParseResult
    {
        public bool Ok { get; set; }
        public string Code { get; set; }
        public string Message { get; set; }
        public ParsedScript Script { get; set; }

        public static ParseResult Fail(string code, string message)
        {
            return new ParseResult { Ok = false, Code = code, Message = message };
        }
    }

    public sealed class UserscriptParser
    {
        private const int MaxSize = 2 * 1024 * 1024;
        private static readonly Regex HeaderStart = new Regex(@"^\s*//\s*==UserScript==\s*$", RegexOptions.Multiline);
        private static readonly Regex HeaderEnd = new Regex(@"^\s*//\s*==/UserScript==\s*$", RegexOptions.Multiline);
        private static readonly Regex MetaLine = new Regex(@"^\s*//\s*@([A-Za-z0-9_-]+)\s*(.*?)\s*$");
        private static readonly Regex MatchPattern = new Regex(@"^(\*|https?):\/\/(\*|\*\.[^\/\*:]+|[^\/\*:]+)\/.*$",
            RegexOptions.IgnoreCase);

        public ParseResult Parse(byte[] content, string sourceName)
        {
            if (content == null || content.Length == 0)
            {
                return ParseResult.Fail("E-IMP-001", "文件为空，未找到 UserScript 头部");
            }
            if (content.Length > MaxSize)
            {
                return ParseResult.Fail("E-IMP-006", "脚本超过 2 MB，无法导入");
            }
            if (content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF)
            {
                return ParseResult.Fail("E-IMP-007", "脚本带 UTF-8 BOM，请另存为 UTF-8 无 BOM 后重试");
            }

            string text;
            try
            {
                text = new UTF8Encoding(false, true).GetString(content);
            }
            catch (DecoderFallbackException)
            {
                return ParseResult.Fail("E-IMP-008", "脚本不是合法的 UTF-8 文本");
            }

            var start = HeaderStart.Match(text);
            if (!start.Success)
            {
                return ParseResult.Fail("E-IMP-001", "缺少 // ==UserScript== 头部");
            }
            var end = HeaderEnd.Match(text, start.Index + start.Length);
            if (!end.Success)
            {
                return ParseResult.Fail("E-IMP-001", "缺少 // ==/UserScript== 结束标记");
            }

            string header = text.Substring(start.Index + start.Length, end.Index - start.Index - start.Length);
            var meta = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in header.Split('\n'))
            {
                var match = MetaLine.Match(line.TrimEnd('\r'));
                if (!match.Success)
                {
                    continue;
                }
                string key = match.Groups[1].Value;
                string value = match.Groups[2].Value.Trim();
                if (value.Length == 0)
                {
                    continue;
                }
                List<string> values;
                if (!meta.TryGetValue(key, out values))
                {
                    values = new List<string>();
                    meta[key] = values;
                }
                values.Add(value);
            }

            string name = First(meta, "name");
            if (string.IsNullOrWhiteSpace(name))
            {
                return ParseResult.Fail("E-IMP-002", "缺少 @name");
            }

            var matches = new List<string>();
            List<string> declaredMatches;
            if (meta.TryGetValue("match", out declaredMatches))
            {
                foreach (var item in declaredMatches)
                {
                    if (!MatchPattern.IsMatch(item))
                    {
                        return ParseResult.Fail("E-IMP-003",
                            "@match 不是有效的匹配模式：" + item + "（仅支持 http/https 通配）");
                    }
                    AddUnique(matches, item);
                }
            }

            List<string> includes;
            if (meta.TryGetValue("include", out includes))
            {
                foreach (var item in includes)
                {
                    if ((item.StartsWith("/") && item.EndsWith("/")) || !MatchPattern.IsMatch(item))
                    {
                        return ParseResult.Fail("E-IMP-010",
                            "@include 使用了正则或不支持的格式：" + item + "；请改用 @match");
                    }
                    AddUnique(matches, item);
                }
            }

            if (matches.Count == 0)
            {
                return ParseResult.Fail("E-IMP-003", "缺少 @match，脚本不会在任何页面生效");
            }

            var grants = new List<string>();
            List<string> grantLines;
            if (meta.TryGetValue("grant", out grantLines))
            {
                foreach (var grant in grantLines.Select(g => g.Trim()).Where(g => g.Length > 0))
                {
                    AddUnique(grants, grant);
                }
            }
            var unsupported = grants.Where(g => !string.Equals(g, "none", StringComparison.OrdinalIgnoreCase)).ToList();
            if (unsupported.Count > 0)
            {
                return ParseResult.Fail("E-IMP-011",
                    "脚本使用了当前版本不支持的 GM 接口：" + string.Join("、", unsupported));
            }

            var requires = new List<string>();
            List<string> requireLines;
            if (meta.TryGetValue("require", out requireLines))
            {
                foreach (var require in requireLines.Select(r => r.Trim()).Where(r => r.Length > 0))
                {
                    AddUnique(requires, require);
                }
            }
            if (requires.Count > 0)
            {
                return ParseResult.Fail("E-IMP-012",
                    "脚本依赖外部资源，当前版本不支持：" + string.Join("、", requires));
            }

            string runAt = NormalizeRunAt(First(meta, "run-at"));
            string version = First(meta, "version");
            if (string.IsNullOrWhiteSpace(version))
            {
                version = "0.0.0";
            }

            string sha = ComputeSha256(content);
            return new ParseResult
            {
                Ok = true,
                Script = new ParsedScript
                {
                    Name = name,
                    Version = version,
                    Matches = matches,
                    RunAt = runAt,
                    Grants = grants,
                    Requires = requires,
                    Sha256 = sha,
                    File = "s_" + sha.Substring(0, 8) + ".user.js",
                    Size = content.Length,
                    SourceFile = sourceName ?? string.Empty
                }
            };
        }

        public static string NormalizeRunAt(string value)
        {
            if (string.Equals(value, "document-start", StringComparison.OrdinalIgnoreCase))
            {
                return "document-start";
            }
            if (string.Equals(value, "document-end", StringComparison.OrdinalIgnoreCase))
            {
                return "document-end";
            }
            return "document-idle";
        }

        public static int CompareVersions(string left, string right)
        {
            string[] a = (left ?? string.Empty).Trim().Split('.');
            string[] b = (right ?? string.Empty).Trim().Split('.');
            int count = Math.Max(a.Length, b.Length);
            for (int i = 0; i < count; i++)
            {
                string x = i < a.Length ? a[i] : "0";
                string y = i < b.Length ? b[i] : "0";
                long nx, ny;
                bool xNum = long.TryParse(x, out nx);
                bool yNum = long.TryParse(y, out ny);
                int cmp = xNum && yNum
                    ? nx.CompareTo(ny)
                    : string.CompareOrdinal(x, y);
                if (cmp != 0)
                {
                    return cmp > 0 ? 1 : -1;
                }
            }
            return 0;
        }

        private static string First(Dictionary<string, List<string>> meta, string key)
        {
            List<string> values;
            return meta.TryGetValue(key, out values) && values.Count > 0 ? values[0] : null;
        }

        private static void AddUnique(List<string> list, string value)
        {
            if (!list.Any(item => string.Equals(item, value, StringComparison.OrdinalIgnoreCase)))
            {
                list.Add(value);
            }
        }

        private static string ComputeSha256(byte[] content)
        {
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(content)).Replace("-", string.Empty).ToLowerInvariant();
            }
        }
    }
}
