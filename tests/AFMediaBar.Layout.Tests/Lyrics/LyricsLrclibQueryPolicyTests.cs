// 验证 LRCLIB 查询词策略：QQ 音乐括号别名剥离、多来源隔离、空歌手回退、请求收敛与括号边界。
using AFMediaBar.Classes.Models;
using AFMediaBar.Classes.Services.Lyrics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AFMediaBar.Layout.Tests;

[TestClass]
public sealed class LyricsLrclibQueryPolicyTests
{
    private static LyricsRequest Request(string title, string artist, string? sourceId = "QQMusic.exe", string separators = "/") =>
        new(title, artist, "", 200, null, PlaybackSourceId: sourceId) { ArtistSeparators = separators };

    [TestMethod]
    public void EmptyArtistFallsBackToBlankSearchForAllPlayers()
    {
        foreach (var source in new string?[] { "QQMusic.exe", "cloudmusic.exe", "Nons", null })
        {
            foreach (var separators in new[] { "/", "" })
            {
                var artists = LyricsSearchQueryPolicy.BuildArtists(Request("39みゅーじっく! (39music!)", "", source, separators));
                CollectionAssert.AreEqual(new[] { "" }, artists.ToArray(), $"source={source ?? "null"} separators={separators}");

                var queries = LyricsSearchQueryPolicy.BuildLrclibQueries(Request("39みゅーじっく! (39music!)", "   ", source, separators));
                Assert.IsTrue(queries.Count >= 1, $"空歌手仍应发起按标题检索: source={source ?? "null"}");
                Assert.IsTrue(queries.All(query => query.Artist == string.Empty));
            }
        }
    }

    [TestMethod]
    public void QqMusicStripsAliasesAndAppendsSingleRawFallbackWithoutCartesianExplosion()
    {
        var request = Request("39みゅーじっく! (39music!)", "MikitoP (みきとP)/初音未来 (初音ミク)", "QQMusic.exe", "/");

        var queries = LyricsSearchQueryPolicy.BuildLrclibQueries(request);

        CollectionAssert.AreEqual(
            new[]
            {
                ("39みゅーじっく!", "MikitoP 初音未来"),
                ("39みゅーじっく!", "MikitoP"),
                ("39みゅーじっく!", "初音未来"),
                ("39みゅーじっく! (39music!)", "MikitoP (みきとP)/初音未来 (初音ミク)")
            },
            queries.ToArray());
    }

    [TestMethod]
    public void NonQqPlayersKeepLegacyTrailingTranslationRule()
    {
        foreach (var source in new string?[] { "Nons", "cloudmusic.exe", null })
        {
            var request = Request("39みゅーじっく! (39music!)", "MikitoP (みきとP)", source, "/");
            var queries = LyricsSearchQueryPolicy.BuildLrclibQueries(request);
            CollectionAssert.AreEqual(
                new[] { ("39みゅーじっく! (39music!)", "MikitoP (みきとP)") },
                queries.ToArray(),
                $"非 QQ 来源不应启用宽去括号规则: source={source ?? "null"}");
        }
    }

    [TestMethod]
    public void QqMusicPreservesVersionMarkersAndStripsAliases()
    {
        Assert.AreEqual("Song (Live)", LyricsSearchQueryPolicy.BuildTitleVariants(Request("Song (Live)", "A"))[0]);
        Assert.AreEqual("Song (Acoustic Version)", LyricsSearchQueryPolicy.BuildTitleVariants(Request("Song (Acoustic Version)", "A"))[0]);
        Assert.AreEqual("１６：２０ (akane ver.)", LyricsSearchQueryPolicy.BuildTitleVariants(Request("１６：２０ (akane ver.)", "A"))[0]);
        Assert.AreEqual("SONG (TV size)", LyricsSearchQueryPolicy.BuildTitleVariants(Request("SONG (TV size)", "A"))[0]);
        Assert.AreEqual("song", LyricsSearchQueryPolicy.BuildTitleVariants(Request("song (very special)", "A"))[0]);
        Assert.AreEqual("炉心融解", LyricsSearchQueryPolicy.BuildTitleVariants(Request("炉心融解 (melt down)", "A"))[0]);
        Assert.AreEqual("深愛", LyricsSearchQueryPolicy.BuildTitleVariants(Request("深愛 (『WHITE ALBUM2~introductory chapter~』挿入歌)", "A"))[0]);
    }

    [TestMethod]
    public void LeadingAndNestedBracketsAreHandledSafely()
    {
        Assert.AreEqual("(G)I-DLE", LyricsSearchQueryPolicy.BuildArtists(Request("TOMBOY", "(G)I-DLE"))[0]);
        Assert.AreEqual("(G)I-DLE", LyricsSearchQueryPolicy.BuildArtists(Request("TOMBOY", "(G)I-DLE (女孩子们)"))[0]);
        Assert.AreEqual("(You Drive Me) Crazy", LyricsSearchQueryPolicy.BuildTitleVariants(Request("(You Drive Me) Crazy", "Britney Spears"))[0]);
        Assert.AreEqual("Title", LyricsSearchQueryPolicy.BuildTitleVariants(Request("Title (TV Anime (Season 2) OP)", "A"))[0]);
        Assert.AreEqual("Song (Live (2024))", LyricsSearchQueryPolicy.BuildTitleVariants(Request("Song (Live (2024))", "A"))[0]);
    }
}
