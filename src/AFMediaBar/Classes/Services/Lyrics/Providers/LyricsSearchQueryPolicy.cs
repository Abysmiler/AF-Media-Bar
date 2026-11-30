// 构造歌词搜索关键词与播放器译名别名；保留请求原文用于评分和展示，不持有外部资源。
using System.Text;
using System.Text.RegularExpressions;
using AFMediaBar.Classes.Models;

namespace AFMediaBar.Classes.Services.Lyrics;

/// <summary>带括号译名的标题和歌手的额外搜索词，不修改媒体快照。/ Search variants for translated metadata.</summary>
internal static partial class LyricsSearchQueryPolicy
{
    public static string WithoutTranslation(string value)
    {
        var match = TranslationSuffix().Match(value);
        // 汉字后缀通常是译名，但已知版本语义不能当作译名去掉。
        return match.Success && !VersionSuffix().IsMatch(match.Value) ? value[..match.Index].Trim() : value.Trim();
    }

    public static IReadOnlyList<string> Build(LyricsRequest request)
    {
        var title = WithoutTranslation(request.Title);
        var artist = string.Join(" ", LyricsArtistPolicy.Split(request).Select(WithoutTranslation));
        var queries = new[] { $"{title} {artist}".Trim(), $"{request.Title} {request.Artist}".Trim() }
            .Concat(string.IsNullOrWhiteSpace(request.ArtistSeparators) ? [] :
                LyricsArtistPolicy.Split(request).Select(value => $"{title} {WithoutTranslation(value)}".Trim()))
            .Append(title)
            .Where(query => query.Length > 0)
            .ToArray();

        // 请求侧归一化：半角中点 ･/全角空格等写法差异折叠成在线曲库常用写法，
        // 解决「ふ･れ･ん･ど･し･た･い」这类 SMTC 标题搜不到候选的问题。保留原写法兜底。
        var normalized = queries.Select(LyricsMetadataNormalizer.Normalize)
            .Where(query => query.Length > 0);
        return queries.Concat(normalized).Distinct(StringComparer.Ordinal).ToArray();
    }

    /// <summary>
    /// LRCLIB 的标题搜索词。QQ 音乐把译名和假名都写进括号，而 LRCLIB 按标题检索，多一个括号就一条都搜不到，
    /// 所以只对 QQ 来源按更宽规则去掉别名括号；原写法由 <see cref="BuildLrclibQueries"/> 在末尾统一兜底一次。
    /// 其它播放器的标题格式不做假设，沿用只去末尾汉字译名的旧规则。
    /// Title search terms for LRCLIB. QQ Music writes translations and kana readings into brackets, which LRCLIB's title
    /// search never matches, so QQ-sourced requests strip alias brackets while <see cref="BuildLrclibQueries"/> keeps a single
    /// original fallback at the end. Other players keep the trailing-translation rule.
    /// </summary>
    internal static IReadOnlyList<string> BuildTitleVariants(LyricsRequest request)
    {
        var title = UsesQQMusicTitles(request) ? WithoutAliases(request.Title) : WithoutTranslation(request.Title);
        return new[] { title, LyricsMetadataNormalizer.Normalize(title) }
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// LRCLIB 的歌手搜索词，规则与标题一致：QQ 来源拆分后去掉别名括号，其它来源沿用旧规则。
    /// 空歌手时返回单元素空串，确保无歌手曲目仍会按标题检索。
    /// Artist search terms for LRCLIB, widened only for QQ Music; always returns at least an empty string when artist is blank.
    /// </summary>
    internal static IReadOnlyList<string> BuildArtists(LyricsRequest request)
    {
        var widened = UsesQQMusicTitles(request);
        if (string.IsNullOrWhiteSpace(request.ArtistSeparators))
            return [widened ? WithoutAliases(request.Artist) : WithoutTranslation(request.Artist)];

        var artists = LyricsArtistPolicy.Split(request)
            .Select(value => widened ? WithoutAliases(value) : WithoutTranslation(value))
            .Where(value => value.Length > 0)
            .ToArray();
        if (artists.Length == 0)
            return [string.Empty];

        return artists.Prepend(string.Join(" ", artists))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// 构造 LRCLIB 的 (标题, 歌手) 查询序列：正常组合在前，QQ 来源仅在末尾追加一次原始 (标题, 歌手) 兜底，
    /// 避免原串与拆分项做笛卡尔积把请求数放大到耗尽单源预算。
    /// Builds the LRCLIB (title, artist) query sequence, appending at most one original-text fallback for QQ Music.
    /// </summary>
    internal static IReadOnlyList<(string Title, string Artist)> BuildLrclibQueries(LyricsRequest request)
    {
        var titles = BuildTitleVariants(request);
        var artists = BuildArtists(request);
        var queries = new List<(string Title, string Artist)>(titles.Count * artists.Count + 1);
        var seen = new HashSet<(string Title, string Artist)>();
        foreach (var title in titles)
        {
            foreach (var artist in artists)
            {
                if (seen.Add((title, artist)))
                    queries.Add((title, artist));
            }
        }

        if (UsesQQMusicTitles(request))
        {
            var rawTitle = request.Title.Trim();
            var rawArtist = request.Artist.Trim();
            if (rawTitle.Length > 0 && seen.Add((rawTitle, rawArtist)))
                queries.Add((rawTitle, rawArtist));
        }

        return queries;
    }

    /// <summary>
    /// QQ 音乐把译名和假名都塞进括号，LRCLIB 按标题检索时一条都搜不到，所以对它把非开头括号当别名去掉。
    /// 开头括号（如 "(G)I-DLE"、"(You Drive Me) Crazy"）与版本描述（Live、Remix、Ver.、TV size 等）保留，
    /// 支持嵌套括号成组剥离，避免留下残缺括号或用原版歌词顶替其它版本。
    /// </summary>
    private static string WithoutAliases(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length == 0) return string.Empty;

        var builder = new StringBuilder(trimmed.Length);
        var index = 0;
        while (index < trimmed.Length)
        {
            if (trimmed[index] is '(' or '（')
            {
                var end = FindMatchingBracket(trimmed, index);
                if (end > index)
                {
                    var group = trimmed[index..(end + 1)];
                    if (index == 0 || AliasVersionSuffix().IsMatch(group))
                        builder.Append(group);
                    index = end + 1;
                    continue;
                }
            }

            builder.Append(trimmed[index]);
            index++;
        }

        var cleared = WhitespaceRun().Replace(builder.ToString(), " ").Trim();
        return cleared.Length > 0 ? cleared : trimmed;
    }

    private static int FindMatchingBracket(string text, int start)
    {
        var depth = 0;
        for (var index = start; index < text.Length; index++)
        {
            if (text[index] is '(' or '（') depth++;
            else if (text[index] is ')' or '）')
            {
                depth--;
                if (depth == 0) return index;
            }
        }

        return -1;
    }

    /// <summary>宽规则只对 QQ 音乐生效：译名和假名的括号写法是它的习惯，别的播放器不假设。
    /// The wider rule applies to QQ Music alone; other players' title formats are not assumed.</summary>
    private static bool UsesQQMusicTitles(LyricsRequest request) =>
        LyricsSourcePolicy.IsCurrentPlaybackSource(request.PlaybackSourceId, LyricsSourceCatalog.QQMusic);

    [GeneratedRegex(@"\s*[（(][^（）()]*[\p{IsCJKUnifiedIdeographs}][^（）()]*[）)]\s*$")]
    private static partial Regex TranslationSuffix();

    [GeneratedRegex("现场|現場|伴奏|翻唱|混音|重制|重製|倍速|live|remix|cover|acoustic|instrumental", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex VersionSuffix();

    /// <summary>去掉括号后剩下的连续空格。</summary>
    [GeneratedRegex(@"[ 　]{2,}")]
    private static partial Regex WhitespaceRun();

    /// <summary>QQ 来源的版本标记比旧规则多认一些写法：Ver.、TV size、试听、カラオケ等。
    /// Version markers recognised for QQ-sourced titles, wider than the legacy rule.</summary>
    [GeneratedRegex(
        @"现场|現場|伴奏|翻唱|混音|重制|重製|倍速|试听|試聽|カラオケ|\b(?:live|remix|cover|acoustic|instrumental|inst|karaoke|tv\s?size|tvsize|short|demo|remaster|ver|version)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AliasVersionSuffix();
}
