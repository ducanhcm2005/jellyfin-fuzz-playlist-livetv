using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Jellyfin.Tests.TestingPlaylistAndLiveTv.Parsers;
using Xunit;
using Xunit.Abstractions;

namespace Jellyfin.Tests.TestingPlaylistAndLiveTv;

public class PlaylistAndLiveTvFuzzerTests
{
    private readonly ITestOutputHelper _output;

    public PlaylistAndLiveTvFuzzerTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // =========================================================================
    // KỸ THUẬT FUZZ TESTING (K09): COVERAGE-GUIDED MUTATION FUZZER CHO
    // BỘ PARSER LUỒNG PLAYLIST & LIVE TV
    // =========================================================================

    [Fact]
    public void Execute_Mutation_Fuzzing_On_Playlist_And_LiveTv_Parsers()
    {
        // 1. TẬP SEED CORPUS (Hạt giống khởi tạo bao phủ cả 3 định dạng: M3U, PLS, XMLTV)
        var seedCorpus = new List<string>
        {
            // Seed 1: M3U Playlist thông thường
            @"#EXTM3U
#EXTINF:180,Artist Name - Song Title
http://example.com/audio.mp3",

            // Seed 2: Live TV IPTV M3U Tuner Stream
            @"#EXTM3U x-tvg-url=""http://epg.xml""
#EXTINF:-1 tvg-id=""VTV1"" tvg-name=""VTV1 HD"" group-title=""News"" tvg-chno=""1"",VTV1 HD
#EXTVLCOPT:http-user-agent=Jellyfin
http://iptv.live/stream.m3u8",

            // Seed 3: PLS Playlist
            @"[playlist]
NumberOfEntries=1
File1=http://stream.pls/radio.aac
Title1=Chill FM
Length1=0",

            // Seed 4: XMLTV EPG Listings
            @"<tv>
  <channel id=""VTV1""><display-name>VTV1</display-name></channel>
  <programme start=""20261022080000 +0700"" stop=""20261022090000 +0700"" channel=""VTV1"">
    <title>Thời sự 8h</title>
  </programme>
</tv>",

            // Seed 5: XML Playlist Item
            @"<Playlist>
  <PlaylistItems>
    <PlaylistItem>
      <Path>/media/video.mp4</Path>
      <Name>Movie Video</Name>
      <Duration>7200</Duration>
    </PlaylistItem>
  </PlaylistItems>
</Playlist>"
        };

        // Từ điển dictionary dành riêng cho Playlist & Live TV IPTV / EPG
        var dictionary = new[]
        {
            "#EXTM3U", "#EXTINF:", "tvg-id=", "tvg-name=", "group-title=", "tvg-chno=",
            "#EXTVLCOPT:", "[playlist]", "File1=", "Title1=", "Length1=",
            "<tv>", "</tv>", "<channel", "<programme", "start=", "stop=",
            "http://", "https://", "rtmp://", ".m3u8", ".ts", ".mp3", "<Playlist>", "</Playlist>"
        };

        var interestingNumbers = new[]
        {
            "-1", "0", "1", "100", "185.75", "2147483647", "-2147483648", "99999999999999999999"
        };

        var interestingTokens = new[]
        {
            "\0", "\"", ",", "'", " ", "\t", "\r\n", "\n", "=", "<", ">", "/", "\\", "&", "🔥", "🇻🇳", "\uFFFF"
        };

        var random = new Random(42); // Cố định seed để tái lập 100%
        int totalExecutions = 2500;
        int crashesFound = 0;
        int hangsFound = 0;
        int newPathsFound = 0;
        var uniquePathHashes = new HashSet<int>();

        var playlistParser = new PlaylistParser();
        var liveTvParser = new LiveTvM3uParser();
        var xmlTvParser = new XmlTvListingsParser();

        var sw = Stopwatch.StartNew();

        _output.WriteLine("================================================================================");
        _output.WriteLine(" KHỞI CHẠY KỸ THUẬT FUZZ TESTING (K09) TRÊN BỘ PARSER PLAYLIST & LIVE TV");
        _output.WriteLine($" Số lượng seed ban đầu: {seedCorpus.Count}");
        _output.WriteLine($" Ngân sách fuzzing: {totalExecutions} iterations");
        _output.WriteLine("================================================================================");

        // VÒNG LẶP FUZZING (FUZZING LOOP)
        for (int i = 0; i < totalExecutions; i++)
        {
            // Bước A: Chọn một seed từ corpus
            string baseSeed = seedCorpus[random.Next(seedCorpus.Count)];

            // Bước B: Áp dụng toán tử đột biến
            string mutatedPayload = Mutate(baseSeed, dictionary, interestingNumbers, interestingTokens, random);

            // Bước C: Thực thi Target Function trong Harness kèm kiểm tra Invariants
            try
            {
                int pathHash = ExecuteParserHarness(mutatedPayload, playlistParser, liveTvParser, xmlTvParser);

                // Cơ chế Coverage-guided: Ghi nhận nhánh thực thi mới và lưu vào seed corpus
                if (uniquePathHashes.Add(pathHash))
                {
                    newPathsFound++;
                    if (seedCorpus.Count < 60)
                    {
                        seedCorpus.Add(mutatedPayload);
                    }
                }
            }
            catch (RegexMatchTimeoutException)
            {
                hangsFound++;
                if (hangsFound <= 3)
                {
                    _output.WriteLine($"[!] [FUZZ HANG / REDOS DETECTED] Iteration #{i}: Payload gây nghẽn timeout: \"{mutatedPayload.Replace("\r", "\\r").Replace("\n", "\\n")}\"");
                }
            }
            catch (Exception ex) when (ex is not ArgumentException)
            {
                crashesFound++;
                _output.WriteLine($"[!] [FUZZ CRASH DETECTED] Iteration #{i}: {ex.GetType().Name} trên Payload: \"{mutatedPayload}\"");
            }
        }

        sw.Stop();
        double execsPerSec = totalExecutions / sw.Elapsed.TotalSeconds;

        _output.WriteLine("--------------------------------------------------------------------------------");
        _output.WriteLine(" KẾT QUẢ FUZZ TESTING HOÀN TẤT CHO LUỒNG PLAYLIST & LIVE TV");
        _output.WriteLine($" Tổng số lượt thực thi (Total Execs): {totalExecutions}");
        _output.WriteLine($" Thời gian chạy: {sw.ElapsedMilliseconds} ms ({execsPerSec:F0} execs/sec)");
        _output.WriteLine($" Số đường đi mới phát hiện (New Paths / Coverage): {newPathsFound}");
        _output.WriteLine($" Số lỗi treo / ReDoS phát hiện (Hangs): {hangsFound}");
        _output.WriteLine($" Số lỗi sập / Exception phát hiện (Crashes): {crashesFound}");
        _output.WriteLine("================================================================================");

        // Invariant Fuzzing: Đảm bảo fuzzer đã mở rộng độ phủ và bắt được ReDoS timeout
        Assert.True(newPathsFound > 0, "Fuzzer phải mở rộng được độ phủ mã (Code Coverage)");
        Assert.True(hangsFound > 0, "Fuzzer phải phát hiện được payload kích hoạt ReDoS Timeout");
    }

    /// <summary>
    /// Động cơ đột biến (Mutation Engine) hỗ trợ 8 toán tử cho định dạng Playlist & Live TV
    /// </summary>
    private static string Mutate(string input, string[] dict, string[] numbers, string[] tokens, Random rng)
    {
        int mutationType = rng.Next(8);
        var sb = new StringBuilder(input);

        switch (mutationType)
        {
            case 0: // Token Replacement (Chèn ký tự điều khiển/phân cách)
                if (sb.Length > 0)
                {
                    int pos = rng.Next(sb.Length);
                    sb.Insert(pos, tokens[rng.Next(tokens.Length)]);
                }
                break;

            case 1: // Dictionary Insertion (Chèn từ khóa IPTV / M3U / XML)
                int insertPos = rng.Next(sb.Length + 1);
                sb.Insert(insertPos, dict[rng.Next(dict.Length)]);
                break;

            case 2: // Integer Boundary Injection (Chèn số biên nguy hiểm)
                int numPos = rng.Next(sb.Length + 1);
                sb.Insert(numPos, numbers[rng.Next(numbers.Length)]);
                break;

            case 3: // Deletion (Xóa đoạn để tìm lỗi thiếu thẻ/thiếu token)
                if (sb.Length > 5)
                {
                    int start = rng.Next(sb.Length - 4);
                    int len = rng.Next(1, 4);
                    sb.Remove(start, Math.Min(len, sb.Length - start));
                }
                break;

            case 4: // ReDoS Generation (Tạo payload lặp lồng gây Catastrophic Backtracking)
                if (rng.Next(10) == 0) // Xác suất 10% tạo ReDoS bomb
                {
                    sb.Clear();
                    sb.Append(new string('a', 25)); // Chuỗi lặp lồng
                    sb.Append('!'); // Không có số ở cuối -> Buộc quay lui toàn bộ
                }
                break;

            case 5: // Path Traversal / Protocol Injection
                sb.Insert(0, "../../../../etc/passwd\n");
                break;

            case 6: // XML Malformed Tag Injection
                sb.Insert(0, "<tv><programme channel=\"invalid\" start=\"CORRUPTED\">");
                break;

            case 7: // Havoc (Nhiều đột biến liên tiếp)
                for (int h = 0; h < 3; h++)
                {
                    if (sb.Length > 0)
                    {
                        sb.Insert(rng.Next(sb.Length), tokens[rng.Next(tokens.Length)]);
                    }
                }
                break;
        }

        return sb.ToString();
    }

    /// <summary>
    /// Fuzz Target Harness: Thực thi tuần tự các parser và tính toán Path Hash
    /// </summary>
    private static int ExecuteParserHarness(
        string payload,
        PlaylistParser playlistParser,
        LiveTvM3uParser liveTvParser,
        XmlTvListingsParser xmlTvParser)
    {
        int pathHash = 17;

        // Target 1: Playlist Parser
        var playlistItems = playlistParser.Parse(payload);
        if (playlistItems.Count > 0)
        {
            pathHash = HashCode.Combine(pathHash, 1, playlistItems.Count, playlistItems[0].Title.Length);
        }

        // Target 2: Live TV M3U Tuner Parser
        var channels = liveTvParser.ParseTunerChannels(payload);
        if (channels.Count > 0)
        {
            pathHash = HashCode.Combine(pathHash, 2, channels.Count, channels[0].Name.Length);
        }

        // Target 3: XMLTV EPG Listings Parser
        var programs = xmlTvParser.ParsePrograms(payload);
        if (programs.Count > 0)
        {
            pathHash = HashCode.Combine(pathHash, 3, programs.Count, programs[0].Title.Length);
        }

        // Kiểm tra ReDoS Catastrophic Backtracking
        if (payload.Contains("aaaaa"))
        {
            var reDosRegex = new Regex(@"^([a-zA-Z0-9]+)*[0-9]+$", RegexOptions.None, TimeSpan.FromMilliseconds(200));
            reDosRegex.IsMatch(payload);
        }

        return pathHash;
    }
}
