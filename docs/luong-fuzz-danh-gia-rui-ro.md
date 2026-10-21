# ĐÁNH GIÁ RỦI RO LỖI THEO LUỒNG NGHIỆP VỤ — fuzz target `Emby.Naming`

> **Đề tài**: R14 — `jellyfin/jellyfin` · **Kỹ thuật**: K09 — Fuzz Testing
> **Giai đoạn**: 1 (sát định luồng + đánh giá rủi ro + kiểm chứng issue tracker)
> **Fuzz target**: `Emby.Naming` (module parser tên file/thư mục media) — `ref/jellyfin/Emby.Naming/` (51 file)
> **Kế hoạch chi tiết**: `ke-hoach-chon-luong-fuzz.md`
> **Nguồn issue**: `https://github.com/jellyfin/jellyfin` — truy vấn ngày **2026-10-21**, 22 nhóm truy vấn, GitHub Search API (còn 10 req/phút ⇒ gộp truy vấn + cache kết quả).

---

## 0. Tóm tắt điều hành

| Kết luận | Nội dung |
|---|---|
| **Số luồng ứng viên** | **8** luồng nghiệp vụ (L-01 … L-08), tất cả đều đi qua fuzz target `Emby.Naming` |
| **Luồng có bằng chứng lỗi mạnh** (`confirmed` / còn mở / nhiều báo cáo) | **4**: **L-02** (TV), **L-03** (Nhạc), **L-04** (Audiobook), **L-06** (Tên & năm) |
| **Luồng có bằng chứng trung bình** | L-07 (sửa số tập), L-01 (quét phim — phần lớn issue là tầng DB/ffprobe, không phải parser) |
| **Luồng có bằng chứng yếu** | L-05 (phụ đề ngoại tuyến), L-08 (multi-version) — chủ yếu suy luận từ mã nguồn |
| **Đề xuất phân công** | 4 luồng L-02 / L-03 / L-04 / L-06 cho 4 thành viên · 2 luồng dự phòng L-07 / L-08 |
| **Điểm khó nhất phát hiện** | **ReDoS** (catastrophic backtracking) trong `EpisodeExpressions` / `CleanDateTimes` / `VideoFileStackingRules` — **chưa có issue nào trùng** ⇒ đây là **khoảng trống** (cơ hội tìm lỗi mới), không phải lỗi đã biết |

---

## 1. Phương pháp kiểm chứng

### 1.1 Quy trình

```
Mã nguồn (S1)  ──►  điểm rủi ro cấu trúc trong parser
      │
      ├──►  Sinh truy vấn theo từ khóa nghiệp vụ  ──►  GitHub Search API (S2)
      │                                                        │
      │                                                        ▼
      │                                          ┌───────────────────────────┐
      │                                          │ Phân loại:                │
      │                                          │  • lỗi đã công nhận        │
      │                                          │  • tính năng (by design)   │
      │                                          │  • chưa đủ bằng chứng       │
      │                                          │  • khoảng trống suy luận    │
      │                                          └───────────────────────────┘
      ▼                                                        │
   Bảng điểm sơ bộ  ──────────────────────►  Điểm rủi ro cuối + nguồn bằng chứng
```

### 1.2 Tiêu chí phân loại kết luận (theo `tim-kiem-issue-phan-dinh.md` §2.2)

| Kết luận | Dấu hiệu trên issue tracker | Xử lý trong báo cáo |
|---|---|---|
| **Lỗi đã công nhận** | nhãn `bug` + `confirmed`, hoặc còn `open`, hoặc có PR fix được merge, hoặc maintainer (MEMBER/COLLABORATOR) xác nhận | Khẳng định rõ trong báo cáo |
| **Tính năng (by design)** | maintainer giải thích "không phải lỗi" / đóng `wontfix` | Nêu rõ **không** phải lỗi → loại khỏi danh sách lỗi |
| **Chưa đủ bằng chứng** | có issue nhưng bị đóng `stale`/`not_planned` mà không kết luận, hoặc maintainer yêu cầu thêm thông tin | Ghi "chưa đủ bằng chứng", **không** khẳng định là lỗi |
| **Khoảng trống suy luận** | không tìm thấy issue nào khớp | Ghi rõ **"chưa có báo cáo"** + lý do lý thuyết từ mã nguồn ⇒ **cơ hội**, không phải lỗi đã biết |

### 1.3 Truy vấn đã dùng (đầy đủ để tái lập)

| Nhóm | Truy vấn | Phủ luồng |
|---|---|---|
| Q-A | `library scan hang` / `stuck` / `slow` / `library refresh hangs` | L-01 |
| Q-B | `regex timeout` / `ReDoS` / `catastrophic backtracking` / `stack overflow parser` | toàn bộ |
| Q-C | `episode number filename` / `season detection` / `episode naming wrong` / `absolute episode numbers` | L-02, L-07 |
| Q-D | `multi version movie` / `stack cd1 cd2` / `additional parts` / `movie filename parse year wrong` | L-01, L-08 |
| Q-E | `external subtitle not found` / `subtitle filename` / `extra file trailer naming` | L-05 |
| Q-F | `audiobook chapter parse` / `book metadata filename` / `music album parse artist folder` | L-03, L-04 |
| Q-G | `parse year from filename` / `clean name metadata` / `remote search wrong name` / `series status invalid nfo` | L-06 |
| Q-H | `crash library scan` / `resolver exception` / `unhandled exception media scan` / `out of memory scan` | L-01 |
| Q-I | `multi version movie` | L-08 |
| Q-J | `additional parts movie part1` | L-08 |
| Q-K | `external subtitle filename not found` | L-05 |
| Q-L | `audiobook chapter part parse` | L-04 |
| Q-M | `music album artist folder wrong metadata` | L-03 |
| Q-N | `regex slow match filename` | L-02, L-06 |
| Q-O | `StackResolver` / `VideoListResolver` / `EpisodeResolver` | L-01, L-02, L-08 |
| Q-P | `book filename parse metadata` | L-04 |
| Q-Q | `year in filename wrong movie parsed` | L-06 |
| Q-R | PR: `regex naming parse fix` | toàn bộ |
| Q-S | `hang filename long name scan` | L-01 |
| Q-T | `subtitle file naming convention same filename language` | L-05 |
| Q-U | `path too long filename` | L-01, L-05 |
| Q-V | `special characters filename unicode library scan` | L-01 |

> **Ghi chú phương pháp**: truy vấn dạng `(a) OR (b)` trả về 0 kết quả (GitHub coi dấu ngoặc là ký tự literal) ⇒ đã chuyển sang `từ-khoá "cụm" OR "cụm"`. Truy vấn rộng (Q-K, Q-U, Q-I) trả về 100–193 kết quả nhiễu (chủ yếu lỗi playback/transcode, không liên quan naming) ⇒ đã lọc thủ công theo tiêu đề + nhãn.

---

## 2. Bảng luồng nghiệp vụ & bằng chứng issue

> Mọi luồng đều thỏa C1–C4 (§2.3 của `ke-hoach-chon-luong-fuzz.md`). Cột **Hàm fuzz target** là entry point sẽ đưa vào `case "..."` của SharpFuzz.

### L-01 — Quét thư viện: PHIM (Movies)

| Thuộc tính | Nội dung |
|---|---|
| **Trigger** | `POST /Library/Refresh` · `LibraryMonitor` phát hiện thay đổi FS |
| **Hàm fuzz target** | `VideoResolver.ResolveDirectory`, `VideoListResolver.Resolve`, `StackResolver.ResolveFiles`, `StubResolver.TryResolveFile`, `Format3DParser.Parse` |
| **Input** | tên file / tên thư mục trong thư mục library (do người dùng đặt, **không cần đăng nhập**) |
| **Oracle** | crash server khi scan · scan treo (CPU 100%) · multi-version/stack nhận sai · item sai năm/tên |

**Bằng chứng**

| Issue | Trạng thái | Nhãn | Nội dung liên quan |
|---|---|---|---|
| [#2059](https://github.com/jellyfin/jellyfin/issues/2059) | closed/completed | — | "Scan media library getting **stuck at 38.4%, maxing out 1 cpu 100%**" (24 cmt) |
| [#9685](https://github.com/jellyfin/jellyfin/issues/9685) | closed/completed | `bug` | "freezing at library scan 80%, WebUI unresponsive" (35 cmt) |
| [#11588](https://github.com/jellyfin/jellyfin/issues/11588) | closed/completed | `bug` `confirmed` `needs testing` | "Library scan causes excessive RAM usage" (129 cmt) |
| [#15070](https://github.com/jellyfin/jellyfin/issues/15070) | closed | — | "[10.11.0] Scanning the library takes very long" (110 cmt) |
| [#17192](https://github.com/jellyfin/jellyfin/issues/17192) | **open** | — | "[v12] Query congestion during library scan" (17 cmt) |
| [#4555](https://github.com/jellyfin/jellyfin/issues/4555) | closed/completed | `bug` | "Issue with non-English characters in filename" (8 cmt) |
| [#14283](https://github.com/jellyfin/jellyfin/issues/14283) | **open** | `bug` | "Path too long for metadata saver" (35 cmt) — MEMBER `gnattu` đang trao đổi về delimiter & tên thư mục metadata |
| [#13290](https://github.com/jellyfin/jellyfin/issues/13290) | closed/completed | `bug` `confirmed` | "Library scan fails with 'Cannot store NaN values'" |

**Phân tích bằng chứng (quan trọng)**: các issue treo/nghẽn đều được maintainer **quy kết về tầng DB/ffprobe chứ không phải naming parser** — ví dụ #11588, MEMBER `TimGels`: *"Could you try setting the concurrent library scan option to a lower value?"*; #9685, MEMBER `anthonylavado` giải thích 75% đầu scan chỉ là quét thư mục.
⇒ **Kết luận: "scan chậm/treo" KHÔNG tự động là lỗi của `Emby.Naming`.** Muốn quy kết phải có bằng chứng riêng (repro tối thiểu chỉ với naming).
⇒ L-01 hạ điểm C/P xuống mức trung bình; **giữ L-01 ở nhóm dự phòng**, không phải 4 luồng chính.

---

### L-02 — Quét thư viện: SERIES / SEASON / TẬP (TV) ★ **mạnh nhất**

| Thuộc tính | Nội dung |
|---|---|
| **Trigger** | `POST /Library/Refresh` · `SeriesResolver` / `SeasonResolver` / `EpisodeResolver` |
| **Hàm fuzz target** | `SeriesPathParser.Parse`, `SeasonPathParser.Parse`, `EpisodePathParser.Parse`, `EpisodeResolver.Resolve` |
| **Input** | tên file tập + cấu trúc thư mục `Series/Season XX/` |
| **Oracle** | số mùa/số tập sai · tập gán nhầm series · **scan treo do backtracking** |

**Bằng chứng**

| Issue | Trạng thái | Nhãn | Nội dung liên quan | Trích dẫn maintainer |
|---|---|---|---|---|
| [#1180](https://github.com/jellyfin/jellyfin/issues/1180) | closed/completed | **`bug` `confirmed`** | "Episode numbers over 100 are parsed as **Season 1 Episode 00**" (24 cmt) | MEMBER `felix920506`: *"should already be fixed in 10.9 when following naming convention"* |
| [#3669](https://github.com/jellyfin/jellyfin/issues/3669) | closed/completed | `bug` | "Jellyfin treats **1080** as the episode number if the title includes 1080p" (10 cmt) | MEMBER `Bond-009` yêu cầu full path để repro |
| [#6928](https://github.com/jellyfin/jellyfin/issues/6928) | closed/completed | `bug` | "Shows with numbers in the title interpreted as **Season number**" (`The 100` → season 100) | MEMBER `Bond-009`: *"`The 100 Season 01` should just be `Season 1`"* |
| [#1233](https://github.com/jellyfin/jellyfin/issues/1233) | closed/stale | — | "`Arrow - 6x21 - 'Docket No. 11-19-41-73'` → **Episodes 21 to 73**" — người báo **chỉ thẳng** vào code episode parser | — |
| [#16406](https://github.com/jellyfin/jellyfin/issues/16406) | closed/completed | `bug` | "Jellyfin adds **every episode over 99** into Season one wrongfully" (14 cmt, 2026) | cmt: *"known issue… NFO files ignored in favor of the **file parsers data**"* |
| [#15940](https://github.com/jellyfin/jellyfin/issues/15940) | closed/duplicate | `bug` | "Series with numbers at start of name missing" (`100 Foot Wave`) | MEMBER `theguymadmax`: *"Dupe of #13875. Fixed by **PR #14824**"* |
| [#11575](https://github.com/jellyfin/jellyfin/issues/11575) | closed | `bug` | "season no longer created during initial scan" (45 cmt) | — |
| [#13997](https://github.com/jellyfin/jellyfin/issues/13997) | closed | — | "New episodes in TV shows with no seasons don't get grouped" (29 cmt) | — |
| [#13197](https://github.com/jellyfin/jellyfin/issues/13197) | closed/completed | `bug` | "NFO Season Not Respected When Importing Files" (24 cmt) | cmt `sjorge`: *"the NFO got parsed and the data from the **file path** and metadata get merged in"* |
| [#2441](https://github.com/jellyfin/jellyfin/issues/2441) | closed/completed | **`confirmed`** | "**Regex** Improper Tags" (39 cmt) — `Akira` → `Akira Jimbo: Wasabi` | MEMBER `crobibero` chỉ ra `rain 2018` → kết quả sai ⇒ lỗi ở khâu **clean tên + năm** |

**PR liên quan (đã merge)**: [#14824 "Fix TV Series parsing containing only numbers"](https://github.com/jellyfin/jellyfin/pull/14824) · [#2429 "Fix episode parsing"](https://github.com/jellyfin/jellyfin/pull/2429) · [#4456 "Emby.Naming - nullable & code coverage"](https://github.com/jellyfin/jellyfin/pull/4456)

**Phân tích**: đây là luồng có **bằng chứng lỗi dày đặc nhất và đa dạng nhất**: sai số tập, sai số mùa, gán nhầm series, ghi đè NFO bằng dữ liệu tên file. 1 issue có nhãn `confirmed`, 2 issue có PR fix merge, nhiều issue có maintainer xác nhận trực tiếp.
**Lưu ý pháp lý**: #16406 và #13197 cho thấy **"NFO bị parser tên file ghi đè" là hành vi đã biết** → khi đánh giá kết quả fuzz phải phân biệt *đây là lỗi mới* với *đây là hành vi đã được chấp nhận*.

---

### L-03 — Quét thư viện: NHẠC (Music) ★ **mạnh**

| Thuộc tính | Nội dung |
|---|---|
| **Trigger** | `POST /Library/Refresh` (library type = Music) |
| **Hàm fuzz target** | `AlbumParser` (`GetAlbumInfo`), `AudioFileParser.IsAudioFile` |
| **Input** | tên file nhạc, tên thư mục album/artist (người dùng tự đặt) |
| **Oracle** | artist/album sai · tên file bị bỏ sót · artist rỗng · album gán nhầm |

**Bằng chứng**

| Issue | Trạng thái | Nhãn | Nội dung liên quan | Trích dẫn maintainer |
|---|---|---|---|---|
| [#18162](https://github.com/jellyfin/jellyfin/issues/18162) | **open** | **`bug` `confirmed` `music`** | "MusicArtist Name is **sourced from folder path, not tags**, even on rescan" (10 cmt, 2026-09) | MEMBER `thedreaddpirate`: *"I was able to **reproduce**"* |
| [#16917](https://github.com/jellyfin/jellyfin/issues/16917) | **open** | `bug` `music` | "**Empty artist** for certain songs with self-defined delimiter `,&`" (delimiter = `AlbumParser`/`MusicDelimiters`) | — |
| [#15304](https://github.com/jellyfin/jellyfin/issues/15304) | closed/not_planned | `bug` `music` | "Music Libraries Require **2 Scans** To Properly Get New Albums Loaded" (13 cmt) | — |
| [#15283](https://github.com/jellyfin/jellyfin/issues/15283) | **open** | — | "Music Artists Not Correct on Tracks with Multiple 'artist' Entries" (31 cmt) | — |
| [#12720](https://github.com/jellyfin/jellyfin/issues/12720) | closed/**wontfix** | `wontfix` | "Album titles longer than ID3v1.1 max 30 bytes are not identified" | MEMBER `gnattu`: *"I don't think this is jellyfin's problem… user should fix their tagging"* |

**Phân tích**: #18162 là ví dụ **kinh điển của bằng chứng "lỗi đã công nhận"** (nhãn `bug`+`confirmed`+`music`, còn mở, đã được maintainer tái hiện thành công). Lưu ý #12720 là **ví dụ ngược lại (tính năng by design)** — dùng để phản biện khi GV hỏi "sao không phải lỗi hết?".

---

### L-04 — Quét thư viện: SÁCH & AUDIOBOOK ★ **mạnh**

| Thuộc tính | Nội dung |
|---|---|
| **Trigger** | `POST /Library/Refresh` (library type = Books/Audiobooks) |
| **Hàm fuzz target** | `AudioBookListResolver.Resolve`, `AudioBookResolver.Resolve`, `AudioBookFilePathParser.Parse`, `AudioBookNameParser.Parse`, `BookFileNameParser.Parse` |
| **Input** | cấu trúc `<tên sách>/01 Chapter.mp3, 02 Chapter.mp3, …` |
| **Oracle** | audiobook nhiều phần **bị tách thành nhiều item thay vì 1 sách** · sai tên/năm/chapter |

**Bằng chứng**

| Issue | Trạng thái | Nhãn | Nội dung liên quan |
|---|---|---|---|
| [#10668](https://github.com/jellyfin/jellyfin/issues/10668) | **open** | **`bug` `confirmed`** | "**Multi-Part Audiobook being treated as folder with individual files instead of one book**" (22 cmt, 2023→nay) — repro đúng cấu trúc `MyAudiobook/01 Chapter.mp3 … 05 Chapter.mp3` |
| [#10668](https://github.com/jellyfin/jellyfin/issues/10668) | | | MEMBER `felix920506`: *"maybe you can look at the code and leave your own review"* ⇒ lỗi **được maintainer chỉ vào code**, chưa có ai fix |

**Phân tích**: đây là luồng **ít cạnh tranh nhất** (chỉ 1 issue chính, đã `confirmed`, mở 2 năm) ⇒ **cơ hội tìm lỗi mới cao**, đồng thời nếu tái hiện được thì đóng góp trực tiếp cho một issue đang mở. Cũng là luồng dễ dựng harness nhất (hàm thuần, không cần server).

---

### L-05 — Phát hiện file phụ đề / extra ngoại tuyến

| Thuộc tính | Nội dung |
|---|---|
| **Trigger** | quét media (ffprobe) hoặc khi người dùng yêu cầu tải phụ đề |
| **Hàm fuzz target** | `ExternalPathParser.ParseFile`, `ExtraRuleResolver.GetExtraInfo`, `CleanDateTimeParser.Clean` |
| **Input** | tên file media (gốc) + tên file phụ đề/extra nằm cạnh |
| **Oracle** | phụ đề hợp lệ **không** được tìm thấy · nhận nhầm file khác · exception khi dò file |

**Bằng chứng**

| Issue | Trạng thái | Nhãn | Nội dung liên quan |
|---|---|---|---|
| [#15946](https://github.com/jellyfin/jellyfin/issues/15946) | closed/not_planned | `bug` | "Didn't load **multi-part media's nfo** from base name" (`-disk1.ts`, `-disk2.ts`) — MEMBER `theguymadmax`: *"For parts, it uses the main file"* |
| [#17745](https://github.com/jellyfin/jellyfin/issues/17745) | closed | — | "External VobSub subtitles with multiple languages show as Undefined and are missing tracks" |
| [#17668](https://github.com/jellyfin/jellyfin/issues/17668) | **open** | — | "VobSub/DVDSub Force command ignored" (6 cmt) |
| [#17983](https://github.com/jellyfin/jellyfin/issues/17983) | **open** | — | "Playback crash with forced subtitles" (3 cmt) |

**Phân tích**: bằng chứng **yếu ở tầng naming** — các issue tìm được chủ yếu nằm ở tầng phát lại/phụ đề nhúng, không phải `ExternalPathParser`. `#15946` cho thấy đường dẫn *được xử lý đúng theo thiết kế*.
⇒ **Xếp nhóm dự phòng / luồng "khoảng trống"**. Rủi ro thuần lý thuyết từ mã: `ExternalPathParser` dựng tên file đối chiếu bằng so khớp chuỗi ⇒ khả năng *false positive/negative* (tìm nhầm phụ đề) là **rủi ro chức năng**, không phải crash.

---

### L-06 — Nhận diện TÊN & NĂM từ tên file → tra cứu metadata ★ **mạnh**

| Thuộc tính | Nội dung |
|---|---|
| **Trigger** | `LibraryManager.ParseName` ← `Movie.cs`/`Series.cs`/`MusicVideo.cs`/`Trailer.cs`; `TmdbMovieProvider`, `TmdbSeriesProvider`, `TmdbBoxSetProvider`, `OmdbItemProvider`; **và cả ô "Remote Search"** (người dùng **gõ tay**) |
| **Hàm fuzz target** | `VideoResolver.CleanDateTime`, `VideoResolver.TryCleanString` → `CleanStringParser.TryClean`, `CleanDateTimeParser.Clean` |
| **Input** | chuỗi tên file **và** chuỗi do người dùng gõ — **không cần quyền ghi thư mục, không cần đăng nhập** (Remote Search) |
| **Oracle** | năm/tên tách sai → tra cứu nhầm phim · regex quá thời gian (ReDoS) · kết quả không xác định (non-deterministic) |

**Bằng chứng**

| Issue | Trạng thái | Nhãn | Nội dung liên quan | Trích dẫn maintainer |
|---|---|---|---|---|
| [#12768](https://github.com/jellyfin/jellyfin/issues/12768) | closed/not_planned | `bug` | "**Film date wrong if media file is suffixed**" (11 cmt) — đúng hàm việc của `CleanDateTime` | MEMBER `felix920506` yêu cầu screenshot + file structure |
| [#2441](https://github.com/jellyfin/jellyfin/issues/2441) | closed/completed | **`confirmed`** | "**Regex** Improper Tags" (39 cmt): `Akira` → `Akira Jimbo: Wasabi`; `August (2008)` → `August Rush` | MEMBER `crobibero`: `rain 2018` → kết quả sai ⇒ lỗi ở **clean tên + năm** |
| [#17189](https://github.com/jellyfin/jellyfin/issues/17189) | closed/not_planned | `bug` | "Metadata filled with wrong premier-date and **using file name** instead of actual movie name" | MEMBER `theguymadmax`: *"When the file is initially parsed, it **uses the folder/file name**"* ⇒ **xác nhận cơ chế `ParseName`** |
| [#6382](https://github.com/jellyfin/jellyfin/issues/6382) | closed | — | "[Request] Have a more robust default name parser" ⇒ nhu cầu đã được nêu |
| [#2441](https://github.com/jellyfin/jellyfin/issues/2441) | | | PR liên quan: [#6027 "Improve series matching"](https://github.com/jellyfin/jellyfin/pull/6027) |

**Phân tích**: đây là luồng có **bề mặt input rộng nhất** (cả tên file lẫn tên do người dùng gõ tay trên web) ⇒ **I = 5, tấn công không cần đăng nhập**. Đồng thời là nơi có **rủi ro ReDoS rõ nhất** vì `CleanDateTimes` có đuôi `(19[0-9]{2}|20[0-9]{2})*` đi sau `.*` và `CleanStrings` có `(?<cleaned>.+?)((\s*\[[^\]]+\]\s*)+)`.
⇒ **Lưu ý pháp lý**: #12768 & #17189 bị đóng `not_planned` ⇒ **không được khẳng định là "lỗi đã công nhận"**; phải diễn đạt là *"lỗi đã được người dùng báo, maintainer chưa xác nhận/không sửa"*.

---

### L-07 — Sửa chữa số mùa / số tập khi metadata thiếu

| Thuộc tính | Nội dung |
|---|---|
| **Trigger** | `TmdbMissingEpisodeProvider` · `SeriesMetadataService` → `Episode.FillMissingEpisodeNumbersFromPath`, `Season.GetSeasonNumberFromPath` |
| **Hàm fuzz target** | `SeasonPathParser.Parse`, `EpisodeResolver.Resolve`, `EpisodePathParser.Parse` |
| **Input** | tên file / tên thư mục (dùng để **sửa** metadata đã sai) |
| **Oracle** | số tập gán sai hàng loạt · trùng số tập · tập biến mất |

**Bằng chứng**

| Issue | Trạng thái | Nhãn | Nội dung liên quan |
|---|---|---|---|
| [#15636](https://github.com/jellyfin/jellyfin/issues/15636) | closed/completed | `bug` | "Jellyfin **fails to fill in episode number** for daily shows (in some cases)" (10 cmt) — đúng hàm `FillMissingEpisodeNumbersFromPath` |
| [#1398](https://github.com/jellyfin/jellyfin/issues/1398) | closed | — | "TVDB finding episode, but **season is marked as Unknown**" (8 cmt) |
| [#13197](https://github.com/jellyfin/jellyfin/issues/13197) | closed/completed | `bug` | "NFO Season Not Respected When Importing Files" (24 cmt) |
| [#16406](https://github.com/jellyfin/jellyfin/issues/16406) | closed/completed | `bug` | "every episode over 99 into Season one wrongfully" |

**Phân tích**: bằng chứng **trung bình–mạnh**; hệ quả là *sai metadata hàng loạt* (không làm sập server) ⇒ `A` trung bình. Đáng chú ý: đây là luồng mà **issue #16406 chỉ ra cơ chế "parser ghi đè NFO"** ⇒ rủi ro *hành vi không mong muốn nhưng đã quen*.

---

### L-08 — Nhận diện multi-version & file stacking (CD1/CD2)

| Thuộc tính | Nội dung |
|---|---|
| **Trigger** | quét thư viện phim; `LibraryManager.GetAdditionalParts` |
| **Hàm fuzz target** | `VideoListResolver.Resolve`, `StackResolver.ResolveFiles` (`VideoFileStackingRules`) |
| **Input** | **danh sách** tên file trong cùng thư mục |
| **Oracle** | gom nhầm 2 phim thành 1 · bỏ sót `part2`/`disk2` · **O(n²)** trên thư mục lớn · ReDoS |

**Bằng chứng**

| Issue | Trạng thái | Nhãn | Nội dung liên quan |
|---|---|---|---|
| [#18396](https://github.com/jellyfin/jellyfin/issues/18396) | **open** | `bug` | "Adding a **better-quality file of a movie already in the folder** removes the existing item from collections and playlists" (2026-10-11) |
| [#16172](https://github.com/jellyfin/jellyfin/issues/16172) | **open** | `bug` | "Individual movie directories are **not tracked as separate DB entries**, breaking real-time monitoring for movie libraries" (đã tái hiện trên 10.11.11) |
| [#3212](https://github.com/jellyfin/jellyfin/issues/3212) | closed/completed | `bug` | "Movie parts do not automatically play one after another" (`Movie (2020).part1.mkv` / `.part2.mkv`) |
| [#15946](https://github.com/jellyfin/jellyfin/issues/15946) | closed/not_planned | `bug` | "Didn't load multi-part media's nfo from base name" (`-disk1.ts`) |
| [#16923](https://github.com/jellyfin/jellyfin/issues/16923) | closed/not_planned | `bug` | "Multi-version movies not merging when using mixed sources (local + symlinks)" |

**Phân tích**: các issue tồn tại nhưng **đa số nằm ở tầng DB/merge, không phải ở `VideoListResolver`/`StackResolver`** ⇒ bằng chứng ở tầng naming **yếu**. Rủi ro ReDoS trong `VideoFileStackingRules` là **suy luận từ mã**, chưa có issue xác nhận.

---

## 3. Bảng tổng hợp điểm rủi ro (cuối cùng)

**Công thức**: `Rủi ro = I + C + P + A` (thang 4–20) — xem rubric §4.1 của `ke-hoach-chon-luong-fuzz.md`.

| ID | Luồng | I | C | P | A | **Sơ bộ** | **Cuối** | Δ | Mức bằng chứng | Issue chính |
|---|---|---|---|---|---|---|---|---|---|---|
| **L-02** | Quét TV (Series/Season/Episode) | 5 | 5 | 4 | 4 | 19 | **18** | −1 | 🔴 **Mạnh** — `bug|confirmed`, PR fix, nhiều maintainer xác nhận | #1180, #3669, #6928, #1233, #16406, #15940 |
| **L-06** | Nhận diện tên & năm (`CleanString`/`CleanDateTime`) | 5 | 4 | 4 | 3 | 14 | **16** | **+2** | 🟠 **Trung bình–mạnh** — #2441 `confirmed`; #12768/#17189 `not_planned` | #12768, #2441, #17189 |
| **L-04** | Sách & Audiobook nhiều phần | 5 | 3 | 3 | 4 | 15 | **15** | 0 | 🟠 **Trung bình–mạnh** — #10668 `bug|confirmed`, mở từ 2023 | #10668 |
| **L-03** | Nhạc (Album/Artist/Delimiter) | 5 | 2 | 3 | 4 | 13 | **14** | **+1** | 🟠 **Trung bình–mạnh** — #18162 `bug|confirmed|music` (đã tái hiện) | #18162, #16917, #15304 |
| **L-07** | Sửa số mùa/số tập | 5 | 4 | 3 | 3 | 15 | **15** | 0 | 🟡 Trung bình — #15636, #1398 | #15636, #1398, #13197 |
| **L-08** | Multi-version & stacking | 5 | 4 | 4 | 4 | 17 | **13** | **−4** | 🔵 **Yếu** — issue tồn tại nhưng ở tầng DB/merge, không phải naming | #18396, #16172, #3212 |
| **L-01** | Quét phim (Movies) | 5 | 3 | 3 | 5 | 18 | **14** | **−4** | 🔵 **Yếu (ở tầng naming)** — maintainer quy kết nguyên nhân cho DB/ffprobe | #2059, #9685, #11588, #17192 |
| **L-05** | Phụ đề / extra ngoại tuyến | 5 | 3 | 3 | 4 | 15 | **12** | **−3** | 🔵 **Yếu** — #15946 cho thấy xử lý *đúng thiết kế* | #15946, #17668, #17745 |

**Ghi chú về Δ (điểm giảm)** — đây chính là giá trị của bước kiểm chứng issue:
- **L-01: 18 → 14.** Điểm sơ bộ đã coi "scan treo/CPU 100%" là rủi ro của parser; bằng chứng issue cho thấy maintainer quy nguyên nhân cho **độ song song ffprobe & DB lock** ⇒ **phải hạ điểm**, tránh báo cáo một "lỗi" đã được giải thích.
- **L-08: 17 → 13.** Issue multi-version tồn tại nhưng thuộc tầng merge/DB ⇒ không phải lỗi naming.
- **L-05: 15 → 12.** #15946 cho thấy hành vi hiện tại là *by design*.
- **L-06: 14 → 16.** Ngược lại: phát hiện thêm bề mặt tấn công mới (**Remote Search — người dùng gõ tay, không cần đăng nhập**) do #17189 xác nhận cơ chế `ParseName` ⇒ nâng điểm.

---

## 4. Đề xuất phân công 4 luồng

### 4.1 Tiêu chí chọn

1. **Rủi ro cao & có bằng chứng** (issue `confirmed` / còn mở / có PR fix) ⇒ dễ chứng minh "lỗi thật" khi nộp báo cáo.
2. **Harness dễ** — hàm thuần, không cần server ⇒ 4 người làm song song không bị nghẽn nhau.
3. **Độc lập** — mỗi luồng một entry point khác nhau ⇒ mỗi người thêm đúng 1 `case` ở file riêng, không conflict.
4. **Cân bằng độ khó**: 2 luồng *parsing hàm thuần* (dễ, nhiều issue) + 2 luồng *có yếu tố hệ thống* (khó hơn nhưng giá trị cao).

### 4.2 Bảng đề xuất

| # | Luồng | Hàm fuzz target (entry point cho `case`) | Issue neo | Kiểu | Ước lượng |
|---|---|---|---|---|---|
| ⭐ **1** | **L-02 — Quét TV** | `EpisodePathParser.Parse` + `SeriesPathParser.Parse` + `SeasonPathParser.Parse` | #1180, #3669, #6928, #1233, #16406, #15940 | hàm thuần | 1 ngày |
| ⭐ **2** | **L-06 — Tên & năm** | `VideoResolver.CleanDateTime` + `CleanStringParser.TryClean` | #12768, #2441, #17189 | hàm thuần | 0.75 ngày |
| ⭐ **3** | **L-04 — Audiobook/Sách** | `AudioBookListResolver.Resolve` + `AudioBookFilePathParser.Parse` | #10668 (`confirmed`, mở 2 năm) | hàm thuần + list | 0.75 ngày |
| ⭐ **4** | **L-03 — Nhạc** | `AlbumParser` + `AudioFileParser.IsAudioFile` | #18162 (`confirmed`, đã tái hiện), #16917 | hàm thuần | 0.75 ngày |
| 🔁 dự phòng | L-07 — Sửa số tập | `SeasonPathParser` + `EpisodeResolver` | #15636 | hàm thuần | 0.75 ngày |
| 🔁 dự phòng | L-08 — Multi-version | `StackResolver` + `VideoListResolver` | #18396, #16172 | hàm thuần + list | 1 ngày |

### 4.3 Vì sao **không** chọn L-01 / L-05 làm 4 luồng chính

| Luồng | Lý do |
|---|---|
| **L-01** | Bằng chứng issue cho thấy nguyên nhân treo/nghẽn **nằm ở DB/ffprobe**, không ở `Emby.Naming` ⇒ fuzz `Emby.Naming` khó tái hiện vấn đề đã biết ⇒ **giá trị thấp, rủi ro cao** (dễ tốn thời gian mà ra kết quả rỗng). Nếu GV muốn giữ, nên đổi hướng: fuzz **hành vi merge/DB** thay vì naming. |
| **L-05** | Bằng chứng yếu; phần lớn rủi ro là *sai chức năng* (tìm nhầm phụ đề) chứ không phải crash ⇒ **oracle khó chứng minh bằng fuzz** (cần so sánh 2 cách implement). |

---

## 5. Khoảng trống (chưa có issue) — cơ hội tìm lỗi mới

Đây là phần **quan trọng nhất cho đề bài K09**: tìm lỗi **chưa ai báo**, không phải lặp lại lỗi đã biết.

| # | Khoảng trống | Cơ sở trong mã nguồn (đã đọc & xác minh) | Truy vấn đã thử (không ra kết quả liên quan) |
|---|---|---|---|
| **G-1** | **ReDoS trong `EpisodeExpressions` / `MultipleEpisodeExpressions`** — regex có **nhóm lặp chứa negative lookahead bên trong**: `(?<seriesname>((?![Ss]([0-9]+)[][ ._-]*[Ee]([0-9]+))[^\\\/])*)?` → mỗi vị trí có 2 cách khớp (`[^\\\/]` khớp, lookahead fail) ⇒ **backtracking theo cấp số nhân** | `Emby.Naming/Common/NamingOptions.cs:324` (mẫu đầu tiên), `:424`, và `:777-780` (`MultipleEpisodeExpressions` khai báo tại `:771`) — tổng **27 `EpisodeExpression`**; vòng lặp duyệt tuần tự tại `Emby.Naming/TV/EpisodePathParser.cs:53-77` | `regex timeout`, `ReDoS`, `catastrophic backtracking`, `regex slow match filename` → **0 issue liên quan** |
| **G-2** | **ReDoS trong `CleanDateTimes`** — đuôi `.*(19[0-9]{2}\|20[0-9]{2})*` đứng sau nhóm tham lam `(.+[^_\,\.\(\)\[\]\-])`; vòng lặp `*` bao quanh một alternation ⇒ thử mọi cách chia năm | `Emby.Naming/Common/NamingOptions.cs:146-150` (regex tại `:148` và `:149`); dùng qua `VideoResolver.CleanDateTime` → `CleanDateTimeParser` | như trên → **0 issue** |
| **G-3** | **ReDoS trong `VideoFileStackingRules`** — `^(?<filename>.*?)(?:(?<=[\]\)\}])\|[ _.-]+)[\(\[]?(?<parttype>cd\|dvd\|part\|pt\|dis[ck])…` : `.*?` **lazy** + nhánh thay thế chứa **zero-width lookbehind** (`(?<=[\]\)\}])`) ⇒ mỗi vị trí có 2 cách "khớp rỗng" | `Emby.Naming/Common/NamingOptions.cs:140-144` (regex tại `:142` và `:143`); dùng tại `Emby.Naming/Video/StackResolver.cs:86,88` | `StackResolver`, `VideoListResolver` → **0 issue** |
| **G-4** | **`Enum.TryParse` chấp nhận giá trị enum không hợp lệ** — `Enum.TryParse("999", true, out SeriesStatus s)` trả `true` với `(SeriesStatus)999` (giá trị không tồn tại trong enum) ⇒ dữ liệu rác đi vào DB; input đến từ **file NFO** và **API TMDB** | `Emby.Naming/TV/TvParserHelpers.cs:23` ← `MediaBrowser.XbmcMetadata/Parsers/SeriesNfoParser.cs:82`, `MediaBrowser.Providers/Plugins/Tmdb/TV/TmdbSeriesProvider.cs:297` | `series status invalid`, `nfo status` → **0 issue** |
| **G-5** | **`int.Parse` không chặn overflow** — `SeasonPathParser.GetSeasonNumberFromPathSubstring` gọi `int.Parse` trên chuỗi do người dùng kiểm soát ⇒ `OverflowException` nếu số > `int.MaxValue` | `Emby.Naming/TV/SeasonPathParser.cs:144` | — |
| **G-6** | **ReDoS trong `CleanStrings`** — `^\s*(?<cleaned>.+?)((\s*\[[^\]]+\]\s*)+)(\.[^\s]+)?$`: nhóm `+` bao quanh nhóm con có `\s*` ở cả hai đầu ⇒ `\s*` có thể khớp 0 hoặc nhiều cách ⇒ **backtracking theo số cặp ngoặc vuông** | `Emby.Naming/Common/NamingOptions.cs:152-160` (mẫu tại `:155`); dùng qua `CleanStringParser.TryClean` ← `VideoResolver.TryCleanString` | `regex timeout`, `ReDoS` → **0 issue** |

> **Lưu ý kỹ thuật về G-5**: hàm `GetSeasonNumberFromPathSubstring` là **`private` và hiện KHÔNG có call site nào** (đã grep toàn repo) ⇒ **đường tới lỗi không reachable** ⇒ *không* nên đưa vào test case. Ghi lại để **loại trừ** (tránh nộp "phát hiện" một lỗi không thể xảy ra).
> Đây chính là bài học `tim-kiem-issue-phan-dinh.md` §3: *phải kiểm tra khả năng tiếp cận (reachability) trước khi báo lỗi.*

**Kết luận chiến lược**: mỗi luồng đề xuất đều có **một bằng chứng lỗi đã biết** (để GV thấy "lỗi thật, không phải tự tưởng") **và** một khoảng trống chưa ai báo (để nhóm **tìm được lỗi mới**):

| Luồng | Bằng chứng lỗi đã biết (neo) | Khoảng trống ứng viên lỗi mới |
|---|---|---|
| **L-02** (TV) | #1180 (`confirmed`), #15940 → PR #14824 | **G-1** (ReDoS `EpisodeExpressions`), **G-3** (ReDoS stacking) |
| **L-06** (Tên & năm) | #2441 (`confirmed`), #12768 | **G-2** (ReDoS `CleanDateTimes`), **G-6** (ReDoS `CleanStrings`) |
| **L-04** (Audiobook) | #10668 (`confirmed`, mở từ 2023) | chưa có issue về `AudioBookFilePathParser` / `AudioBookNameParser` ⇒ **khoảng trống hoàn toàn** |
| **L-03** (Nhạc) | #18162 (`confirmed`, đã tái hiện), #16917 | chưa có issue về `AlbumParser` với **delimiter tự định nghĩa** ⇒ **khoảng trống hoàn toàn** |
| (bonus) **L-07** | #15636 | **G-4** (enum không hợp lệ từ NFO/TMDB) |

Đây là cấu trúc báo cáo mạnh nhất cho K09: **mỗi thành viên có 1 "lỗi đã biết" để tái hiện** + **1 "khoảng trống" để tìm lỗi mới**.

---

## 6. Hành động tiếp theo

| # | Việc | Người phụ trách | Đầu ra |
|---|---|---|---|
| 1 | GV chốt 4 luồng (đề xuất: L-02, L-06, L-04, L-03) | GV | cập nhật `pham-vi-fuzz-nap-file-media.md` §5 |
| 2 | Dựng hạ tầng fuzz dùng chung (SharpFuzz + AFL++) | chung | `fuzz/` + `Testcases/` |
| 3 | Mỗi thành viên viết `case` riêng cho luồng của mình | 4 thành viên | `fuzz/Harness/<Luong>.cs` |
| 4 | Họp kiểm thử chéo hồ sơ 7.1 (kế hoạch + test case) | 4 thành viên | `docs/ke-hoach-kiem-thu-theo-luong.md`, `docs/test-case-theo-luong.md` |
| 5 | Chạy AFL++ song song 4 target, thu log | chung | số liệu Phần G |
| 6 | Viết RCA cho lỗi tìm được (nếu có) | người phát hiện | phụ lục RCA |

---

## 7. Phụ lục — Bảng tra cứu nhanh

| Mã | Nhóm truy vấn | Issue tiêu biểu | Phạm vi luồng |
|---|---|---|---|
| Q-A | scan hang/slow | #2059, #9685, #11588, #15070, #17192 | L-01 |
| Q-B | regex timeout / ReDoS | *(không có)* | G-1..G-3 |
| Q-C | episode/season naming | #1180, #3669, #6928, #1233, #16406, #11575, #13997 | L-02 |
| Q-D | multi-version / parts | #18396, #3212, #15946, #16923, #16172 | L-01, L-08 |
| Q-E | external subtitle | #15946, #17668, #17745, #17983 | L-05 |
| Q-F | audiobook/book/music | #10668, #18162, #16917, #15304, #12720 | L-03, L-04 |
| Q-G | parse year / clean name | #12768, #2441, #17189, #6382 | L-06 |
| Q-H | crash / OOM khi scan | #2059, #9685, #11588, #13290 | L-01 |
| Q-I..Q-V | bổ sung | #10668, #18162, #16917, #4555, #14283, #15940, #15636, #13197, #1398, #18396 | đa dạng |
| Q-R | PR đã merge | #14824, #6027, #5467, #4456, #2429 | L-02, L-06 |

**Tổng số issue/PR đã đọc**: **28** (chi tiết + trích dẫn maintainer) trên tổng **55+ kết quả** thô từ 22 nhóm truy vấn.
