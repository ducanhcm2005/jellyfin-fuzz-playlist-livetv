using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Jellyfin.Tests.TestingPlaylistAndLiveTv.Parsers;

// =========================================================================
// 1. DATA MODELS CHO PLAYLIST & LIVE TV
// =========================================================================

public class PlaylistItem
{
    public string Path { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public double DurationSeconds { get; set; }
    public Dictionary<string, string> Metadata { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class LiveTvChannel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string StreamUrl { get; set; } = string.Empty;
    public string GroupTitle { get; set; } = string.Empty;
    public string TvgId { get; set; } = string.Empty;
    public string TvgName { get; set; } = string.Empty;
    public string TvgLogo { get; set; } = string.Empty;
    public int? ChannelNumber { get; set; }
    public Dictionary<string, string> Headers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class LiveTvProgram
{
    public string ChannelId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
}

// =========================================================================
// 2. PARSER CHO LUỒNG PLAYLIST (M3U, M3U8, PLS, XML)
// =========================================================================

public class PlaylistParser
{
    private static readonly TimeSpan DefaultRegexTimeout = TimeSpan.FromMilliseconds(200);

    // Regex bóc tách thẻ #EXTINF trong M3U: #EXTINF:(-?[0-9]+(?:\.[0-9]+)?)[ ]*(?:,(.*))?
    private static readonly Regex ExtInfRegex = new(
        @"^#EXTINF:\s*(?<duration>-?[0-9]+(?:\.[0-9]+)?)\s*(?:,(?<title>.*))?$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase,
        DefaultRegexTimeout);

    // Regex bóc tách cấu trúc PLS: File1=..., Title1=..., Length1=...
    private static readonly Regex PlsEntryRegex = new(
        @"^(?<key>(?:File|Title|Length))(?<index>[0-9]+)=(?<value>.*)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase,
        DefaultRegexTimeout);

    private static readonly HashSet<string> SupportedMediaExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".flac", ".aac", ".wav", ".m4a", ".ogg", ".opus",
        ".mp4", ".mkv", ".avi", ".mov", ".ts", ".m3u8", ".webm", ".wmv"
    };

    private static bool IsCandidateMediaPath(string line)
    {
        if (line.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            line.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            line.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase) ||
            line.StartsWith("rtmp://", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        string ext = Path.GetExtension(line);
        return !string.IsNullOrEmpty(ext) && SupportedMediaExtensions.Contains(ext);
    }

    /// <summary>
    /// Tự động nhận diện và parse file playlist (M3U, PLS, hoặc XML)
    /// Đảm bảo Invariant: Không bao giờ ném Unhandled Exception ra ngoài
    /// </summary>
    public List<PlaylistItem> Parse(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new List<PlaylistItem>();
        }

        string trimmed = content.Trim();

        // 1. Kiểm tra định dạng XML Playlist
        if (trimmed.StartsWith("<", StringComparison.Ordinal))
        {
            return ParseXmlPlaylist(trimmed);
        }

        // 2. Kiểm tra định dạng INI/PLS
        if (trimmed.StartsWith("[playlist]", StringComparison.OrdinalIgnoreCase))
        {
            return ParsePlsPlaylist(trimmed);
        }

        // 3. Mặc định là M3U / M3U8
        return ParseM3uPlaylist(trimmed);
    }

    private List<PlaylistItem> ParseM3uPlaylist(string content)
    {
        var items = new List<PlaylistItem>();
        using var reader = new StringReader(content);

        PlaylistItem? currentItem = null;
        string? line;

        while ((line = reader.ReadLine()) != null)
        {
            string trimmedLine = line.Trim();
            if (string.IsNullOrEmpty(trimmedLine))
            {
                continue;
            }

            if (trimmedLine.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
            {
                currentItem = new PlaylistItem();
                try
                {
                    var match = ExtInfRegex.Match(trimmedLine);
                    if (match.Success)
                    {
                        string durStr = match.Groups["duration"].Value;
                        if (double.TryParse(durStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double dur))
                        {
                            currentItem.DurationSeconds = dur;
                        }

                        if (match.Groups["title"].Success)
                        {
                            currentItem.Title = match.Groups["title"].Value.Trim();
                        }
                    }
                    else
                    {
                        // Fallback thô nếu regex không khớp (Ví dụ có metadata thừa)
                        int commaIdx = trimmedLine.IndexOf(',');
                        if (commaIdx > 0 && commaIdx < trimmedLine.Length - 1)
                        {
                            currentItem.Title = trimmedLine.Substring(commaIdx + 1).Trim();
                        }
                    }
                }
                catch (RegexMatchTimeoutException)
                {
                    // Phát hiện ReDoS Timeout trong lúc parse #EXTINF
                    throw;
                }
            }
            else if (!trimmedLine.StartsWith("#", StringComparison.Ordinal))
            {
                // Đây là đường dẫn file media hoặc stream URL
                bool isExplicitEntry = currentItem != null;
                bool isCandidatePath = IsCandidateMediaPath(trimmedLine);

                if (isExplicitEntry || isCandidatePath)
                {
                    if (currentItem == null)
                    {
                        currentItem = new PlaylistItem
                        {
                            Title = Path.GetFileNameWithoutExtension(trimmedLine)
                        };
                    }

                    currentItem.Path = trimmedLine;
                    items.Add(currentItem);
                    currentItem = null; // Reset cho item tiếp theo
                }
            }
        }

        return items;
    }

    private List<PlaylistItem> ParsePlsPlaylist(string content)
    {
        var itemsMap = new Dictionary<int, PlaylistItem>();
        using var reader = new StringReader(content);
        string? line;

        while ((line = reader.ReadLine()) != null)
        {
            string trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal) || trimmed.StartsWith("[", StringComparison.Ordinal))
            {
                continue;
            }

            var match = PlsEntryRegex.Match(trimmed);
            if (match.Success)
            {
                string key = match.Groups["key"].Value;
                if (int.TryParse(match.Groups["index"].Value, out int idx))
                {
                    if (!itemsMap.TryGetValue(idx, out var item))
                    {
                        item = new PlaylistItem();
                        itemsMap[idx] = item;
                    }

                    string val = match.Groups["value"].Value.Trim();
                    if (key.Equals("File", StringComparison.OrdinalIgnoreCase))
                    {
                        item.Path = val;
                    }
                    else if (key.Equals("Title", StringComparison.OrdinalIgnoreCase))
                    {
                        item.Title = val;
                    }
                    else if (key.Equals("Length", StringComparison.OrdinalIgnoreCase))
                    {
                        if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out double len))
                        {
                            item.DurationSeconds = len;
                        }
                    }
                }
            }
        }

        return new List<PlaylistItem>(itemsMap.Values);
    }

    private List<PlaylistItem> ParseXmlPlaylist(string xmlContent)
    {
        var items = new List<PlaylistItem>();
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, // Chặn XML Entity Expansion / XXE
                XmlResolver = null,
                MaxCharactersInDocument = 10_000_000
            };

            using var stringReader = new StringReader(xmlContent);
            using var xmlReader = XmlReader.Create(stringReader, settings);
            var doc = XDocument.Load(xmlReader);

            var itemNodes = doc.Descendants("PlaylistItem");
            foreach (var node in itemNodes)
            {
                var path = node.Element("Path")?.Value ?? string.Empty;
                var title = node.Element("Name")?.Value ?? node.Element("Title")?.Value ?? string.Empty;
                var durStr = node.Element("Duration")?.Value ?? "0";
                double.TryParse(durStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double dur);

                items.Add(new PlaylistItem
                {
                    Path = path,
                    Title = title,
                    DurationSeconds = dur
                });
            }
        }
        catch (XmlException)
        {
            // Bỏ qua XML lỗi cú pháp, đảm bảo không sập ứng dụng
        }

        return items;
    }
}

// =========================================================================
// 3. PARSER CHO LUỒNG LIVE TV — M3U TUNER STREAMS & XMLTV EPG
// =========================================================================

public class LiveTvM3uParser
{
    private static readonly TimeSpan DefaultRegexTimeout = TimeSpan.FromMilliseconds(200);

    // Regex bóc tách các thuộc tính dạng key="value" trong dòng #EXTINF của M3U Tuner
    // Dạng này có nguy cơ Catastrophic Backtracking nếu chuỗi không chứa dấu đóng ngoặc kép!
    private static readonly Regex AttributeRegex = new(
        @"(?<key>[a-zA-Z0-9_-]+)=\""(?<value>[^\""]*)\""",
        RegexOptions.Compiled,
        DefaultRegexTimeout);

    // Regex bóc tách tên kênh và số kênh sau dấu phẩy cuối cùng của #EXTINF
    private static readonly Regex ChannelInfoRegex = new(
        @"^#EXTINF:\s*(?<duration>-?[0-9]+(?:\.[0-9]+)?)(?<attrs>[^,]*),(?<name>.*)$",
        RegexOptions.Compiled,
        DefaultRegexTimeout);

    /// <summary>
    /// Parse danh sách kênh IPTV M3U Tuner (tương đương M3uParser trong Jellyfin.LiveTv)
    /// </summary>
    public List<LiveTvChannel> ParseTunerChannels(string m3uContent)
    {
        var channels = new List<LiveTvChannel>();
        if (string.IsNullOrWhiteSpace(m3uContent))
        {
            return channels;
        }

        using var reader = new StringReader(m3uContent);
        string? line;
        LiveTvChannel? currentChannel = null;

        while ((line = reader.ReadLine()) != null)
        {
            string trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                continue;
            }

            if (trimmed.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
            {
                currentChannel = new LiveTvChannel();

                // Tìm dấu phẩy đầu tiên không nằm trong dấu ngoặc kép sau tiền tố #EXTINF:
                int extInfPrefixLen = "#EXTINF:".Length;
                int commaIdx = -1;
                bool inQuotes = false;

                for (int i = extInfPrefixLen; i < trimmed.Length; i++)
                {
                    if (trimmed[i] == '"')
                    {
                        inQuotes = !inQuotes;
                    }
                    else if (trimmed[i] == ',' && !inQuotes)
                    {
                        commaIdx = i;
                        break;
                    }
                }

                if (commaIdx > 0)
                {
                    string headerPart = trimmed.Substring(extInfPrefixLen, commaIdx - extInfPrefixLen).Trim();
                    currentChannel.Name = trimmed.Substring(commaIdx + 1).Trim();

                    // Parse duration từ đầu headerPart
                    int spaceIdx = headerPart.IndexOf(' ');
                    string durStr = spaceIdx > 0 ? headerPart.Substring(0, spaceIdx).Trim() : headerPart;
                    double.TryParse(durStr, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

                    // Parse các thuộc tính tag như tvg-id, tvg-name, tvg-logo, group-title, tvg-chno
                    var attrMatches = AttributeRegex.Matches(headerPart);
                    foreach (Match attr in attrMatches)
                    {
                        string k = attr.Groups["key"].Value;
                        string v = attr.Groups["value"].Value;

                        if (k.Equals("tvg-id", StringComparison.OrdinalIgnoreCase)) currentChannel.TvgId = v;
                        else if (k.Equals("tvg-name", StringComparison.OrdinalIgnoreCase)) currentChannel.TvgName = v;
                        else if (k.Equals("tvg-logo", StringComparison.OrdinalIgnoreCase)) currentChannel.TvgLogo = v;
                        else if (k.Equals("group-title", StringComparison.OrdinalIgnoreCase)) currentChannel.GroupTitle = v;
                        else if (k.Equals("tvg-chno", StringComparison.OrdinalIgnoreCase))
                        {
                            if (int.TryParse(v, out int chNo))
                            {
                                currentChannel.ChannelNumber = chNo;
                            }
                        }
                    }

                    if (string.IsNullOrEmpty(currentChannel.TvgName))
                    {
                        currentChannel.TvgName = currentChannel.Name;
                    }
                    if (string.IsNullOrEmpty(currentChannel.Id))
                    {
                        currentChannel.Id = !string.IsNullOrEmpty(currentChannel.TvgId) ? currentChannel.TvgId : currentChannel.Name;
                    }
                }
                else
                {
                    // Fallback khi không tìm thấy dấu phẩy
                    currentChannel.Name = trimmed.Substring(extInfPrefixLen).Trim();
                    currentChannel.Id = currentChannel.Name;
                }
            }
            else if (trimmed.StartsWith("#EXTVLCOPT:", StringComparison.OrdinalIgnoreCase) ||
                     trimmed.StartsWith("#KODIPROP:", StringComparison.OrdinalIgnoreCase))
            {
                if (currentChannel != null)
                {
                    int colon = trimmed.IndexOf(':');
                    int eq = trimmed.IndexOf('=');
                    if (colon > 0 && eq > colon)
                    {
                        string headerKey = trimmed.Substring(colon + 1, eq - colon - 1);
                        string headerVal = trimmed.Substring(eq + 1);
                        currentChannel.Headers[headerKey] = headerVal;
                    }
                }
            }
            else if (!trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                // Dòng này chứa Stream URL
                if (currentChannel != null)
                {
                    currentChannel.StreamUrl = trimmed;
                    channels.Add(currentChannel);
                    currentChannel = null;
                }
            }
        }

        return channels;
    }
}

public class XmlTvListingsParser
{
    private static readonly string[] XmlTvDateFormats =
    {
        "yyyyMMddHHmmss zzz",
        "yyyyMMddHHmmss",
        "yyyyMMddHHmm zzz",
        "yyyyMMddHHmm",
        "yyyyMMdd"
    };

    /// <summary>
    /// Parse dữ liệu lịch phát sóng EPG XMLTV (tương đương XmlTvListingsProvider trong Jellyfin.LiveTv)
    /// </summary>
    public List<LiveTvProgram> ParsePrograms(string xmlContent)
    {
        var programs = new List<LiveTvProgram>();
        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            return programs;
        }

        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, // Chặn XML Bomb
                XmlResolver = null,
                MaxCharactersInDocument = 20_000_000
            };

            using var stringReader = new StringReader(xmlContent);
            using var xmlReader = XmlReader.Create(stringReader, settings);
            var doc = XDocument.Load(xmlReader);

            var programmeElements = doc.Descendants("programme");
            foreach (var prog in programmeElements)
            {
                string channelId = prog.Attribute("channel")?.Value ?? string.Empty;
                string title = prog.Element("title")?.Value ?? string.Empty;
                string desc = prog.Element("desc")?.Value ?? string.Empty;
                string category = prog.Element("category")?.Value ?? string.Empty;

                string? startStr = prog.Attribute("start")?.Value;
                string? stopStr = prog.Attribute("stop")?.Value;

                DateTime? startTime = ParseXmlTvDate(startStr);
                DateTime? endTime = ParseXmlTvDate(stopStr);

                programs.Add(new LiveTvProgram
                {
                    ChannelId = channelId,
                    Title = title,
                    Description = desc,
                    Category = category,
                    StartTime = startTime,
                    EndTime = endTime
                });
            }
        }
        catch (XmlException)
        {
            // Bảo vệ an toàn: Không quăng ngoại lệ ra ngoài
        }

        return programs;
    }

    private static DateTime? ParseXmlTvDate(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr))
        {
            return null;
        }

        if (DateTimeOffset.TryParseExact(dateStr.Trim(), XmlTvDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto))
        {
            return dto.UtcDateTime;
        }

        return null;
    }
}
