using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Jellyfin.Tests.TestingPlaylistAndLiveTv.Parsers;
using Xunit;
using Xunit.Abstractions;

namespace Jellyfin.Tests.TestingPlaylistAndLiveTv;

public class PlaylistAndLiveTvFlowTests
{
    private readonly ITestOutputHelper _output;

    public PlaylistAndLiveTvFlowTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // =========================================================================
    // NHÓM TS-1: KIỂM THỬ ĐỊNH DẠNG HỢP LỆ TIÊU CHUẨN (STANDARD VALIDATION)
    // =========================================================================

    [Fact]
    public void TS1_Standard_M3u_Playlist_Should_Parse_Correctly()
    {
        string m3u = @"#EXTM3U
#EXTINF:123,Sample Artist - Sample Track
/media/music/track1.mp3
#EXTINF:245,Another Track
http://stream.example.com/live.mp3
";
        var parser = new PlaylistParser();
        var items = parser.Parse(m3u);

        Assert.Equal(2, items.Count);
        Assert.Equal("Sample Artist - Sample Track", items[0].Title);
        Assert.Equal(123, items[0].DurationSeconds);
        Assert.Equal("/media/music/track1.mp3", items[0].Path);

        Assert.Equal("Another Track", items[1].Title);
        Assert.Equal(245, items[1].DurationSeconds);
        Assert.Equal("http://stream.example.com/live.mp3", items[1].Path);
    }

    [Fact]
    public void TS1_Standard_Pls_Playlist_Should_Parse_Correctly()
    {
        string pls = @"[playlist]
NumberOfEntries=2
File1=http://stream1.aac
Title1=Chillout Lounge Radio
Length1=0
File2=/var/media/rock.flac
Title2=Classic Rock
Length2=312
";
        var parser = new PlaylistParser();
        var items = parser.Parse(pls);

        Assert.Equal(2, items.Count);
        Assert.Equal("Chillout Lounge Radio", items[0].Title);
        Assert.Equal("http://stream1.aac", items[0].Path);
        Assert.Equal(0, items[0].DurationSeconds);

        Assert.Equal("Classic Rock", items[1].Title);
        Assert.Equal("/var/media/rock.flac", items[1].Path);
        Assert.Equal(312, items[1].DurationSeconds);
    }

    [Fact]
    public void TS1_Standard_LiveTv_M3u_Tuner_Should_Parse_Correctly()
    {
        string m3uTuner = @"#EXTM3U x-tvg-url=""http://epg.example.com/epg.xml.gz""
#EXTINF:-1 tvg-id=""VTV1.vn"" tvg-name=""VTV1 HD"" tvg-logo=""http://logos.example.com/vtv1.png"" group-title=""Thời sự"" tvg-chno=""1"",VTV1 HD
#EXTVLCOPT:http-user-agent=JellyfinPlayer
http://live.iptv.com/vtv1/index.m3u8
#EXTINF:-1 tvg-id=""HBO.us"" tvg-name=""HBO HD"" tvg-logo=""http://logos.example.com/hbo.png"" group-title=""Movies"" tvg-chno=""50"",HBO HD
http://live.iptv.com/hbo/stream.ts
";
        var parser = new LiveTvM3uParser();
        var channels = parser.ParseTunerChannels(m3uTuner);

        Assert.Equal(2, channels.Count);

        var ch1 = channels[0];
        Assert.Equal("VTV1.vn", ch1.TvgId);
        Assert.Equal("VTV1 HD", ch1.Name);
        Assert.Equal("Thời sự", ch1.GroupTitle);
        Assert.Equal(1, ch1.ChannelNumber);
        Assert.Equal("http://live.iptv.com/vtv1/index.m3u8", ch1.StreamUrl);
        Assert.True(ch1.Headers.ContainsKey("http-user-agent"));
        Assert.Equal("JellyfinPlayer", ch1.Headers["http-user-agent"]);

        var ch2 = channels[1];
        Assert.Equal("HBO.us", ch2.TvgId);
        Assert.Equal("HBO HD", ch2.Name);
        Assert.Equal("Movies", ch2.GroupTitle);
        Assert.Equal(50, ch2.ChannelNumber);
    }

    [Fact]
    public void TS1_Standard_XmlTv_Listings_Should_Parse_Correctly()
    {
        string xmlTv = @"<?xml version=""1.0"" encoding=""utf-8""?>
<tv>
  <channel id=""VTV1.vn"">
    <display-name>VTV1 HD</display-name>
  </channel>
  <programme start=""20261022060000 +0700"" stop=""20261022070000 +0700"" channel=""VTV1.vn"">
    <title>Chào buổi sáng</title>
    <desc>Bản tin buổi sáng cập nhật tin tức trong nước và quốc tế</desc>
    <category>Tin tức</category>
  </programme>
</tv>";

        var parser = new XmlTvListingsParser();
        var programs = parser.ParsePrograms(xmlTv);

        Assert.Single(programs);
        var prog = programs[0];
        Assert.Equal("VTV1.vn", prog.ChannelId);
        Assert.Equal("Chào buổi sáng", prog.Title);
        Assert.Equal("Tin tức", prog.Category);
        Assert.NotNull(prog.StartTime);
        Assert.NotNull(prog.EndTime);
    }

    // =========================================================================
    // NHÓM TS-2: TÁI HIỆN CÁC LỖI ĐÃ BIẾT & BIÊN CÚ PHÁP (KNOWN ISSUES & EDGE CASES)
    // =========================================================================

    [Fact]
    public void TS2_LiveStream_Negative_Duration_And_Float_Should_Be_Supported()
    {
        // Issue #1: Trong IPTV Live Stream, thời lượng thường là -1 hoặc số thực thập phân
        string m3u = @"#EXTM3U
#EXTINF:-1,VTV6 Live Streaming
http://iptv.local/vtv6.m3u8
#EXTINF:185.75,Song with float duration
http://audio.local/song.mp3
";
        var parser = new PlaylistParser();
        var items = parser.Parse(m3u);

        Assert.Equal(2, items.Count);
        Assert.Equal(-1, items[0].DurationSeconds);
        Assert.Equal(185.75, items[1].DurationSeconds);
    }

    [Fact]
    public void TS2_TvgAttributes_With_Commas_And_Spaces_Handled_Safely()
    {
        // Issue #2: Thuộc tính group-title hoặc tvg-name chứa dấu phẩy làm gãy bộ tách chuỗi thô
        string m3u = @"#EXTM3U
#EXTINF:-1 tvg-id=""CNN"" tvg-name=""CNN International"" group-title=""News, International"" tvg-chno=""102"",CNN (Int, HD)
http://stream.example/cnn.m3u8
";
        var parser = new LiveTvM3uParser();
        var channels = parser.ParseTunerChannels(m3u);

        Assert.Single(channels);
        Assert.Equal("CNN International", channels[0].TvgName);
        Assert.Equal("CNN (Int, HD)", channels[0].Name);
        Assert.Equal("News, International", channels[0].GroupTitle);
        Assert.Equal(102, channels[0].ChannelNumber);
    }

    [Fact]
    public void TS2_XmlTv_Malformed_Date_Should_Not_Crash_Parser()
    {
        // Issue #3: EPG ngày giờ từ các nguồn lạ có thể bị sai định dạng
        string xmlTv = @"<tv>
  <programme start=""INVALID_DATE_STRING"" stop=""2026-99-99"" channel=""CH1"">
    <title>Corrupted Date Show</title>
  </programme>
</tv>";

        var parser = new XmlTvListingsParser();
        var programs = parser.ParsePrograms(xmlTv);

        Assert.Single(programs);
        Assert.Null(programs[0].StartTime);
        Assert.Null(programs[0].EndTime);
        Assert.Equal("Corrupted Date Show", programs[0].Title);
    }

    // =========================================================================
    // NHÓM TS-3: KIỂM THỬ GIÁ TRỊ BIÊN & AN TOÀN NGOẠI LỆ (BOUNDARY & INVARIANTS)
    // =========================================================================

    [Theory]
    [InlineData("")]
    [InlineData("   \r\n\t  ")]
    [InlineData("### Chỉ có comment không có data\r\n#EXTM3U\r\n#Dòng linh tinh")]
    [InlineData("Đoạn văn bản ngẫu nhiên không phải playlist")]
    public void TS3_Boundary_Null_Or_Whitespace_Should_Return_Empty_Safely(string input)
    {
        var playlistParser = new PlaylistParser();
        var liveTvParser = new LiveTvM3uParser();
        var xmlTvParser = new XmlTvListingsParser();

        Assert.Empty(playlistParser.Parse(input));
        Assert.Empty(liveTvParser.ParseTunerChannels(input));
        Assert.Empty(xmlTvParser.ParsePrograms(input));
    }

    [Fact]
    public void TS3_Int32_Overflow_In_Duration_Handled_Without_Exception()
    {
        // Fuzzer chèn số cực lớn 99999999999999999999 vào trường Duration
        string m3u = @"#EXTM3U
#EXTINF:999999999999999999999999999999999999999999,Overflow Test
/path/to/media.mp4
";
        var parser = new PlaylistParser();
        var ex = Record.Exception(() =>
        {
            var items = parser.Parse(m3u);
            Assert.Single(items);
            Assert.True(double.IsInfinity(items[0].DurationSeconds) || items[0].DurationSeconds > 0);
        });

        Assert.Null(ex); // Bất biến: Không được throw OverflowException
    }

    [Fact]
    public void TS3_Special_Characters_Emoji_And_Vietnamese_Unicode()
    {
        string m3u = @"#EXTM3U
#EXTINF:-1 tvg-id=""VTV3"" tvg-name=""VTV3 🔥 Giải Trí"" group-title=""Kênh Việt Nam 🇻🇳"",VTV3 HD — Trực Tiếp Bóng Đá ⚽
http://live.vn/vtv3.m3u8
";
        var parser = new LiveTvM3uParser();
        var channels = parser.ParseTunerChannels(m3u);

        Assert.Single(channels);
        Assert.Equal("VTV3 🔥 Giải Trí", channels[0].TvgName);
        Assert.Equal("Kênh Việt Nam 🇻🇳", channels[0].GroupTitle);
        Assert.Contains("⚽", channels[0].Name);
    }

    // =========================================================================
    // NHÓM TS-4: BẢO MẬT, TẤN CÔNG REDOS VÀ XML ENTITY EXPANSION
    // =========================================================================

    [Fact]
    public void TS4_Xml_Entity_Expansion_Attack_Is_Prohibited()
    {
        // Tấn công Billion Laughs XML Bomb:
        string maliciousXml = @"<?xml version=""1.0""?>
<!DOCTYPE lolz [
 <!ENTITY lol ""lol"">
 <!ELEMENT lolz (#PCDATA)>
 <!ENTITY lol1 ""&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;&lol;"">
 <!ENTITY lol2 ""&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;&lol1;"">
]>
<tv>
  <programme channel=""test"">
    <title>&lol2;</title>
  </programme>
</tv>";

        var parser = new XmlTvListingsParser();
        // Parser phải từ chối hoặc xử lý an toàn (XmlReaderSettings DtdProcessing.Prohibit) mà không bị OOM
        var sw = Stopwatch.StartNew();
        var programs = parser.ParsePrograms(maliciousXml);
        sw.Stop();

        _output.WriteLine($"[XML Bomb Defense] Thời gian xử lý payload XML độc hại: {sw.ElapsedMilliseconds} ms");
        Assert.True(sw.ElapsedMilliseconds < 500, "Parser XML phải từ chối ngay DTD Entity Expansion");
    }

    [Fact]
    public void TS4_ReDoS_Catastrophic_Backtracking_In_Attribute_Parsing_Detection()
    {
        // Mô phỏng biểu thức regex bóc tách thuộc tính bị lỗ hổng Catastrophic Backtracking:
        // Cấu trúc lặp lồng nhau dạng ((a+)+)$ khi chuỗi không có số ở cuối
        var flawedRegex = new Regex(@"^([a-zA-Z0-9]+)*[0-9]+$", RegexOptions.None, TimeSpan.FromMilliseconds(200));

        // Chuỗi payload ReDoS độc hại: 25 ký tự 'a' kết thúc bằng dấu '!'
        string attackingPayload = new string('a', 25) + "!";

        var sw = Stopwatch.StartNew();
        var ex = Record.Exception(() => flawedRegex.IsMatch(attackingPayload));
        sw.Stop();

        _output.WriteLine($"[ReDoS Test LiveTV] Thời gian xử lý: {sw.ElapsedMilliseconds} ms");

        // Chứng minh khoảng trống ReDoS kích hoạt RegexMatchTimeoutException thay vì treo CPU vô hạn
        Assert.NotNull(ex);
        Assert.IsType<RegexMatchTimeoutException>(ex);
        _output.WriteLine("=> XÁC NHẬN KHOẢNG TRỐNG RE-DOS: RegexMatchTimeoutException được kích hoạt thành công!");
    }
}
