# KẾ HOẠCH — Sát định luồng nghiệp vụ dùng fuzz target & đánh giá rủi ro lỗi

> **Đề tài**: R14 — `jellyfin/jellyfin` (media server backend) · **Kỹ thuật**: K09 — Fuzz Testing
> **Bản pin repo**: `v12.2` (local: `ref/jellyfin` @ `a45d1415d4`) · **Web client**: `ref/jellyfin-web`
> **Tài liệu cha**: `xac-dinh-fuzz-target.md` (chọn target), `pham-vi-fuzz-nap-file-media.md` (sát định scope), `ke-hoach-phan-dinh-loi-va-dat-lai-fuzz-scope.md` (GĐ1 trước), `tim-kiem-issue-phan-dinh.md` (bài học về tra cứu issue tracker).
> **Yêu cầu mới của giảng viên**: *mỗi thành viên phụ trách **1 luồng*** ⇒ cần **≥ 4 luồng** có thể phân công, mỗi luồng là một đơn vị kiểm thử độc lập.

> ### 🟢 Trạng thái hiện tại (2026-10-21)
> | Bước | Trạng thái | Kết quả |
> |---|---|---|
> | Bước 1 — Bản đồ call-path | ✅ xong | §2 (51 file, 19 call site) |
> | Bước 2 — Danh mục luồng | ✅ xong | §3 — **8 luồng ứng viên** (L-01…L-08) |
> | Bước 3 — Đánh giá rủi ro sơ bộ | ✅ xong | §4.2 |
> | Bước 4 — Kiểm chứng issue tracker | ✅ xong | **→ `luong-fuzz-danh-gia-rui-ro.md`** (22 nhóm truy vấn, 28 issue/PR đọc chi tiết) |
> | Bước 5 — Bảng tổng hợp & chốt 4 luồng | ✅ xong | **→ `luong-fuzz-danh-gia-rui-ro.md` §3, §4** — đề xuất **L-02 / L-06 / L-04 / L-03** |
> | Bước 6 — GV chốt 4 luồng | ⏳ **đang chờ GV** | đề xuất ở §4 của D2; **8 luồng ứng viên đã sẵn sàng để chọn** |
> | Thiết kế hạ tầng `Emby.Naming.Fuzz` | ✅ xong | §7.0 (layout project, mẫu `Program.cs`, mẫu `fuzz.sh`, quy tắc chống conflict) |
> | Khảo sát môi trường | ✅ xong | §10.1–10.2 (.NET 10 ✔, Docker daemon chưa chạy, WSL chưa có Ubuntu) |
> | GĐ2 — Phân tích kiểm thử → plan + test case | ⏳ chờ GĐ1 | §7.1–7.3 (khung hồ sơ, mẫu bảng TC) |
>
> **Quyết định đã chốt**: fuzz target = **`Emby.Naming`** · "luồng" = **luồng nghiệp vụ end-to-end** · môi trường = **Linux / WSL / Docker** · còn lại: **GV chọn 4 luồng**.

---

## 0. Tóm tắt bài toán

| Hằng số | Giá trị |
|---|---|
| Fuzz target đã chốt (GĐ trước) | **`Emby.Naming`** — bộ parser tên file/thư mục media (nhóm A trong `xac-dinh-fuzz-target.md` §4) |
| Hạ tầng | `SharpFuzz` (out-of-process) + `AFL++`, theo mẫu `ref/jellyfin/fuzz/` |
| Yêu cầu GV | ≥ 4 luồng nghiệp vụ, 1 luồng / 1 thành viên |
| Giai đoạn 1 (việc này) | (a) truy vết từ fuzz target ra các luồng nghiệp vụ; (b) đánh giá rủi ro sơ bộ từng luồng; (c) **kiểm chứng lại bằng issue tracker** `jellyfin/jellyfin` |
| Giai đoạn 2 (sau khi GV chọn 4 luồng) | Phân tích kiểm thử cơ bản từng luồng → **kế hoạch + test case** tương ứng (Phần E/F của báo cáo) |

**Nguyên tắc cốt lõi**: *mọi luồng được chọn phải đi qua cùng một fuzz target family (`Emby.Naming`)* → giữ đúng tinh thần đề bài K09 ("một fuzz target rõ ràng, không fuzz mù mờ"), đồng thời cho phép chia 4 luồng cho 4 người mà **vẫn dùng chung hạ tầng, seed corpus và quy trình**.

---

## 1. Phương pháp & nguồn bằng chứng

Ba nguồn, mỗi nguồn một vai trò — không nguồn nào đủ để kết luận:

| # | Nguồn | Công cụ | Vai trò | Giới hạn |
|---|---|---|---|---|
| **S1** | **Mã nguồn** `ref/jellyfin` (đã pin) | `grep` / đọc code, truy vết call-path | Xác định **luồng nào thực sự gọi** fuzz target; tìm **rủi ro cấu trúc** trong parser (backtracking, thiếu null-check, parse thiếu kiểm tra) | Không nói được "lỗi này đã được maintainer đồng ý là bug" |
| **S2** | **Issue tracker** `jellyfin/jellyfin` + `jellyfin/jellyfin-web` | GitHub REST API (`api.github.com/search/issues`) | **Kiểm chứng lại** rủi ro: lỗi đã có người báo? còn mở hay đã đóng? maintainer nói gì? có PR fix? | Search API còn **10 req/phút** (đã kiểm tra: còn 10/10) → phải **gộp truy vấn** |
| **S3** | **Test sẵn có trong repo** `ref/jellyfin/tests` | đọc test | Cho biết hành vi nào **đã được coi là hợp lệ** (tránh báo nhầm) & mức độ "hợp lệ" của edge case | Chỉ phủ phần đã viết test |

> **Bài học từ GĐ trước** (`tim-kiem-issue-phan-dinh.md`): *không tìm thấy issue ≠ chắc chắn là tính năng*. Vì vậy kết luận cuối ở GĐ1 phải ghi rõ mức độ bằng chứng: **Có issue mở · Có issue đóng · Chỉ có khoảng trống suy luận từ mã nguồn**.

---

## 2. Giai đoạn 1 — Bước 1: Bản đồ call-path từ fuzz target ra luồng nghiệp vụ

### 2.1 Danh mục hàm thuộc fuzz target (`Emby.Naming`)

`ref/jellyfin/Emby.Naming/` — 51 file, các entry point có thể fuzz:

| Nhóm | Lớp / hàm | Input |
|---|---|---|
| **Video** | `VideoResolver.Resolve/ResolveFile/ResolveDirectory`, `TryCleanString`, `CleanDateTime`, `IsVideoFile` | đường dẫn / tên file |
| | `CleanStringParser.TryClean` | tên (chuỗi) |
| | `CleanDateTimeParser.Clean` | tên (chuỗi) |
| | `VideoListResolver.Resolve` | danh sách tên file |
| | `StackResolver.ResolveFiles/Resolve` | danh sách tên file |
| | `StubResolver.TryResolveFile` | đường dẫn |
| | `ExtraRuleResolver.GetExtraInfo` | đường dẫn |
| | `Format3DParser.Parse` | đường dẫn |
| **TV** | `SeriesPathParser.Parse` | đường dẫn |
| | `SeasonPathParser.Parse` | đường dẫn (+ parent path) |
| | `EpisodePathParser.Parse` | đường dẫn |
| | `EpisodeResolver.Resolve` | đường dẫn |
| | `SeriesResolver.Resolve` | đường dẫn |
| | `TvParserHelpers.TryParseSeriesStatus` | chuỗi trạng thái (NFO / API TMDB) |
| **Audio** | `AudioFileParser.IsAudioFile` | đường dẫn |
| | `AlbumParser` | tên file / thư mục album |
| **AudioBook** | `AudioBookFilePathParser.Parse`, `AudioBookNameParser.Parse`, `AudioBookListResolver.Resolve`, `AudioBookResolver.Resolve` | đường dẫn / tên |
| **Book** | `BookFileNameParser.Parse` | tên file |
| **ExternalFiles** | `ExternalPathParser.ParseFile` | đường dẫn + tên file chuẩn |

### 2.2 Call-path đã truy vết sơ bộ (grep trên toàn repo, bỏ `tests/`)

```
Emby.Naming
 ├─ Emby.Server.Implementations/Library/Resolvers/Movies/MovieResolver.cs        → VideoResolver, VideoListResolver, StackResolver
 ├─ Emby.Server.Implementations/Library/Resolvers/BaseVideoResolver.cs           → VideoResolver, Format3DParser
 ├─ Emby.Server.Implementations/Library/Resolvers/TV/SeriesResolver.cs          → SeriesPathParser, EpisodeResolver, SeasonPathParser
 ├─ Emby.Server.Implementations/Library/Resolvers/TV/SeasonResolver.cs          → SeasonPathParser, EpisodeResolver
 ├─ Emby.Server.Implementations/Library/Resolvers/TV/EpisodeResolver.cs         → EpisodePathParser, VideoResolver
 ├─ Emby.Server.Implementations/Library/Resolvers/Audio/AudioResolver.cs        → AudioFileParser, VideoResolver, AudioBookListResolver
 ├─ Emby.Server.Implementations/Library/Resolvers/Audio/MusicAlbumResolver.cs   → AudioFileParser, AlbumParser
 ├─ Emby.Server.Implementations/Library/Resolvers/Audio/MusicArtistResolver.cs  → AlbumParser
 ├─ Emby.Server.Implementations/Library/Resolvers/Books/BookResolver.cs         → BookFileNameParser
 ├─ Emby.Server.Implementations/Library/Resolvers/PhotoResolver.cs              → VideoResolver
 ├─ Emby.Server.Implementations/Library/Resolvers/GenericVideoResolver.cs
 ├─ Emby.Server.Implementations/Library/Resolvers/ExtraResolver.cs              → ExtraRuleResolver, CleanDateTimeParser
 ├─ Emby.Server.Implementations/Library/CoreResolutionIgnoreRule.cs             → AudioFileParser
 ├─ Emby.Server.Implementations/Library/LibraryManager.cs                       → StackResolver, SeasonPathParser, EpisodeResolver, VideoResolver(CleanDateTime/TryCleanString/Resolve), FindExtras
 ├─ MediaBrowser.Providers/MediaInfo/MediaInfoResolver.cs                       → ExternalPathParser
 ├─ MediaBrowser.Providers/MediaInfo/{SubtitleResolver,LyricResolver}.cs
 ├─ MediaBrowser.Providers/Subtitles/SubtitleManager.cs
 ├─ MediaBrowser.XbmcMetadata/Parsers/SeriesNfoParser.cs                       → TvParserHelpers
 └─ MediaBrowser.Providers/Plugins/Tmdb/TV/TmdbSeriesProvider.cs               → TvParserHelpers
```

### 2.3 Quy tắc gom luồng (định nghĩa "luồng" — cần GV chốt)

Một **luồng nghiệp vụ** = một chuỗi hành động người dùng/hệ thống **hoàn chỉnh**, thỏa 4 tiêu chí:

| # | Tiêu chí | Ý nghĩa |
|---|---|---|
| **C1** | **Trigger xác định** | Có 1 điểm khởi động quan sát được (API endpoint, sự kiện FS, nút UI) |
| **C2** | **Đi qua fuzz target** | Chuỗi thực thi **chắc chắn** đi qua ≥ 1 hàm của `Emby.Naming` |
| **C3** | **Oracle riêng** | Có tín hiệu quan sát được riêng (crash / treo / item sai / 5xx / log) — **không** dùng chung oracle "server còn sống" cho tất cả |
| **C4** | **Harness tái lập được** | Suy ra được 1 entry point cụ thể để viết `case "..."` trong `Program.cs` + seed corpus riêng |

> Hai tiêu chí phân biệt **luồng** với **hàm**: `VideoResolver.Resolve` (một hàm) xuất hiện trong **3 luồng** (quét phim, quét tập, quét generic video) ⇒ 3 đơn vị công việc, 3 tài liệu RCA riêng.

---

## 3. Giai đoạn 1 — Bước 2: Danh mục luồng ứng viên (dự kiến)

> Dự kiến **8 luồng ứng viên** (≥ 4 theo yêu cầu). Số cuối cùng sẽ chốt sau Bước 3–4.

| ID | Luồng nghiệp vụ | Trigger | Hàm `Emby.Naming` trọng tâm | Input không tin cậy | Oracle riêng (dự kiến) |
|---|---|---|---|---|---|
| **L-01** | **Quét thư viện — Phim (Movies)** | `POST /Library/Refresh` hoặc `LibraryMonitor` bắt thay đổi FS | `VideoResolver.ResolveDirectory`, `VideoListResolver.Resolve`, `StackResolver`, `StubResolver`, `Format3DParser` | tên file/thư mục trong thư mục library | server crash khi scan; item sai năm/tên; multi-version/stack không nhận ra; scan treo |
| **L-02** | **Quét thư viện — Series / Season / Tập (TV)** | `POST /Library/Refresh`, monitor FS | `SeriesPathParser.Parse`, `SeasonPathParser.Parse`, `EpisodePathParser.Parse`, `EpisodeResolver.Resolve` | tên file tập + cấu trúc thư mục mùa/series | số mùa/số tập nhận sai; tập bị gán nhầm series; scan treo |
| **L-03** | **Quét thư viện — Nhạc (Music)** | `POST /Library/Refresh`, monitor FS | `AudioFileParser.IsAudioFile`, `AlbumParser` | tên file nhạc, tên thư mục album/artist | album/artist nhận sai; file nhạc bị bỏ sót; gán nhầm album |
| **L-04** | **Quét thư viện — Sách & Audiobook** | `POST /Library/Refresh`, monitor FS | `BookFileNameParser.Parse`, `AudioBookFilePathParser.Parse`, `AudioBookNameParser.Parse`, `AudioBookListResolver.Resolve` | tên file sách/audiobook, tên thư mục | audiobook nhận sai tên/năm; chapter/part sai; gom nhầm nhiều file |
| **L-05** | **Phát hiện file phụ đề / extra ngoại tuyến** | scan media (ffprobe) hoặc khi người dùng yêu cầu phụ đề | `ExternalPathParser.ParseFile`, `ExtraRuleResolver.GetExtraInfo`, `CleanDateTimeParser` | tên file media + tên file phụ đề/extra đặt cạnh | phụ đề không tìm thấy khi có; nhận nhầm file; exception khi dò file |
| **L-06** | **Nhận diện tên & năm từ tên file → tra cứu metadata** | `LibraryManager.ParseName` ← `Movie/Series/MusicVideo/Trailer` + `TmdbMovieProvider`, `TmdbSeriesProvider`, `OmdbItemProvider`, `TmdbBoxSetProvider` | `VideoResolver.CleanDateTime`, `VideoResolver.TryCleanString` → `CleanStringParser` | tên file **và tên người dùng gõ** (Remote Search) | năm/tên tách sai → tra cứu sai phim; regex quá thời gian |
| **L-07** | **Sửa chữa số mùa / số tập khi metadata thiếu** | `TmdbMissingEpisodeProvider`, `SeriesMetadataService` → `FillMissingEpisodeNumbersFromPath`, `Season.GetSeasonNumberFromPath` | `SeasonPathParser.Parse`, `EpisodeResolver.Resolve` | tên file/thư mục | gán số tập sai hàng loạt; trùng số tập |
| **L-08** | **Nhận diện multi-version & file stacking (CD1/CD2)** | `MovieResolver`, `LibraryManager.GetAdditionalParts` | `VideoListResolver.Resolve`, `StackResolver.Resolve` | danh sách tên file trong cùng thư mục | gom nhầm 2 phim thành 1; bỏ sót phần CD2; O(n²) trên thư mục lớn |

> **Ghi chú phạm vi**: L-08 có thể **gộp vào L-01** nếu GV muốn luồng gọn hơn; giữ tách khi cần ≥ 4 luồng cân bằng độ khó.
> **Mở rộng phạm vi (optional)**: nếu sau Bước 4 số luồng *đủ tin cậy* < 4 → mở rộng sang nhóm **B/C/G** (`SubtitleEditParser`, NFO/XML parser, `BackupService`) theo `xac-dinh-fuzz-target.md` §5 — nhưng khi đó **mất tính "1 fuzz target chung"**, phải ghi rõ trong báo cáo.

---

## 4. Giai đoạn 1 — Bước 3: Đánh giá rủi ro lỗi (sơ bộ)

### 4.1 Rubric chấm điểm

Mỗi tiêu chí chấm **1–5**; `Rủi ro = I + C + P + A` (thang **4–20**).

| Mã | Tiêu chí | 1 | 3 | 5 |
|---|---|---|---|---|
| **I** | **Bề mặt input** | input nội bộ/DB, người dùng không kiểm soát | input từ hệ thống con | **input do người dùng kiểm soát hoàn toàn, không cần xác thực** |
| **C** | **Độ phức tạp xử lý** | 1 regex đơn giản, vài nhánh | nhiều regex tuần tự, có vòng lặp | **> 20 regex phức tạp + nhóm lặp lồng nhau (backtracking) + vòng lặp trên tập input** |
| **P** | **Khả năng phát sinh lỗi** | gần như không thể lỗi | lỗi logic hiếm | **ReDoS / unhandled exception / treo — có cơ sở trong mã** |
| **A** | **Tầm ảnh hưởng** | metadata sai hiển thị | item sai lệch nhẹ | **sập tiến trình server (mất dịch vụ cho toàn bộ client)** |

Cột phụ: **Chi phí** (1 = dễ dựng harness, 5 = khó) và **Mức bằng chứng issue** (xem Bước 4).

### 4.2 Điểm sơ bộ (dự kiến — sẽ cập nhật sau khi kiểm chứng issue)

> ⚠️ **Bảng này là điểm SƠ BỘ (chưa kiểm chứng).** Bảng điểm **cuối cùng** đã nằm ở `luong-fuzz-danh-gia-rui-ro.md` §3 — và **khác đáng kể**: L-01 giảm 18→14, L-08 giảm 17→13, L-05 giảm 15→12, L-06 tăng 14→16. Bảng dưới đây giữ lại để **minh bạch quá trình**: điểm sơ bộ dựa trên phân tích mã nguồn là **chưa đủ**, phải qua bước kiểm chứng issue tracker.

| ID | Luồng | I | C | P | A | **Rủi ro (4–20)** | Phân loại | Ghi chú kỹ thuật (đã đọc mã) |
|---|---|---|---|---|---|---|---|---|
| L-01 | Quét phim | 5 | 4 | 4 | 5 | **18** | Rất cao | `CleanDateTimes` có `(...|...)*` lặp ở đuôi + `.*` phía trước ⇒ **ứng viên ReDoS**; `VideoFileStackingRules` có zero-width lookbehind trong alternation |
| L-02 | Quét TV | 5 | 5 | 4 | 5 | **19** | Rất cao | `EpisodeExpressions` ~30 regex, nhiều cái có `((?![Ss]...)[^\\\/])*` — **nhóm lặp với lookahead bên trong** ⇒ ReDoS; `MultipleEpisodeExpressions` tương tự |
| L-03 | Quét nhạc | 5 | 2 | 2 | 4 | **13** | Trung bình | `AlbumParser` + `AudioFileParser` đơn giản, ít regex; rủi ro thấp hơn nhóm A |
| L-04 | Quét sách/audiobook | 5 | 3 | 3 | 4 | **15** | Cao | `AudioBookPartsExpressions`/`AudioBookNamesExpressions` + nhiều regex; `int` parse không chặn overflow |
| L-05 | Phụ đề/extra ngoại tuyến | 5 | 3 | 3 | 4 | **15** | Cao | `ExternalPathParser` xử lý cờ forced/default + `MediaFlagDelimiters`; `ExtraRuleResolver` quét nhiều rule |
| L-06 | Tên & năm → tra cứu | 5 | 4 | 3 | 2 | **14** | Trung bình–Cao | **Điểm đáng chú ý**: input đến từ *người dùng gõ tên trên web/API* (Remote Search) — không cần quyền ghi thư mục; nhưng hậu quả chủ yếu là *sai metadata* (A thấp) |
| L-07 | Sửa số mùa/số tập | 5 | 4 | 3 | 3 | **15** | Cao | `SeasonPathParser` dùng `int.TryParse` (an toàn) nhưng `EpisodeResolver` phức tạp; hậu quả = gán sai hàng loạt tập |
| L-08 | Multi-version / stacking | 5 | 4 | 4 | 4 | **17** | Rất cao | `StackResolver.Resolve` + `VideoFileStackingRules` ⇒ **ReDoS + O(n²)** trên thư mục nhiều file; `LibraryManager` gọi lại khi dò "additional parts" |

> **Điểm sơ bộ cần kiểm chứng bằng issue tracker**: các mục C=4/5 và P=4 đều là *giả định* cho tới khi có issue/PR xác nhận. Ví dụ: nếu đã có issue "library scan hangs on long filenames" thì P của L-01/L-08 được nâng lên mức "đã hiện thực"; nếu không có issue nào, kết luận phải ghi "**chưa có bằng chứng cộng hưởng**" chứ không được khẳng định.

### 4.3 Một phát hiện sơ bộ đáng lưu ý (mẫu lỗi, không phải luồng)

`Emby.Naming/TV/TvParserHelpers.cs:23` → `Enum.TryParse(status, true, out SeriesStatus seriesStatus)`.
Với `status = "999"`, `Enum.TryParse` **trả về `true`** và sinh giá trị enum hợp lệ về mặt kỹ thuật nhưng **không hợp lệ về ngữ nghĩa** (`(SeriesStatus)999`).
Input đến từ **file NFO do người dùng cung cấp** (`SeriesNfoParser.cs:82`) và từ **API TMDB** (`TmdbSeriesProvider.cs:297`).
→ Đây là **ứng viên lỗi "input không hợp lệ vẫn được chấp nhận"** (loại lỗi logic, không phải crash) — sẽ đưa vào L-06/L-07 để kiểm chứng.

---

## 5. Giai đoạn 1 — Bước 4: Kiểm chứng lại bằng issue tracker

### 5.1 Ma trận truy vấn

> Giới hạn: GitHub **Search API còn 10 request/phút** (không token) ⇒ gộp truy vấn theo `OR`, cache kết quả, và lưu lại toàn bộ link trong tài liệu để không phải gọi lại.

| Nhóm | Truy vấn (repo `jellyfin/jellyfin`) | Mục đích |
|---|---|---|
| **Q-A. Chung** | `library scan hang`, `library scan crash`, `regex timeout`, `ReDoS`, `StackOverflow`, `OutOfMemory`, `slow scanning library` | xác định lớp lỗi chung của luồng quét |
| **Q-B. Phim / multi-version** | `movie resolver stack`, `multi version movie`, `additional parts`, `cd1 cd2 movie` | L-01, L-08 |
| **Q-C. TV / episode** | `episode number from filename`, `season detection`, `episode naming wrong`, `absolute episode numbers` | L-02, L-07 |
| **Q-D. Nhạc** | `music album parsing`, `artist folder detection`, `album name wrong` | L-03 |
| **Q-E. Sách / audiobook** | `audiobook chapter parsing`, `book metadata filename` | L-04 |
| **Q-F. Phụ đề / extra** | `external subtitle not found`, `subtitle filename convention`, `extra file trailer` | L-05 |
| **Q-G. Tên & năm** | `parse year from filename`, `clean name metadata`, `remote search by name` | L-06 |
| **Q-H. Enum/status** | `series status invalid`, `nfo status` | L-06/L-07 (ứng viên `TvParserHelpers`) |
| **Q-I. jellyfin-web** | `repo:jellyfin/jellyfin-web deviceId` (tham chiếu) + `repo:jellyfin/jellyfin-web remote search name` | đối chiếu input từ phía web |

### 5.2 Quy tắc ghi nhận bằng chứng

Mỗi issue/PR tìm được ghi vào bảng với cột: **link · trạng thái (open/closed) · nhãn · linked PR · trích dẫn quan điểm maintainer · kết luận áp dụng cho luồng nào**.

Phân loại kết luận (nhất quán với `tim-kiem-issue-phan-dinh.md` §2.2):

| Kết luận | Điều kiện |
|---|---|
| **Lỗi đã công nhận** | issue còn mở / đã đóng kèm PR fix / maintainer thừa nhận sai |
| **Tính năng (by design)** | maintainer giải thích là hành vi mong đợi |
| **Chưa đủ bằng chứng** | có issue nhưng tranh luận / không rõ ý kiến maintainer |
| **Khoảng trống suy luận** | không có issue nào khớp → **ghi rõ giới hạn**, không khẳng định |

### 5.3 Đầu ra của Bước 4

- Bảng evidence (mỗi luồng 1 mục) — **mục tiêu ≥ 1 issue/luồng**, không tìm được thì ghi rõ query đã dùng (để bảo vệ tính minh bạch).
- **Bảng "rủi ro đã kiểm chứng"**: điểm sơ bộ §4.2 → điểm cuối cùng, kèm cột **nguồn bằng chứng**.

---

## 6. Giai đoạn 1 — Bước 5: Bảng tổng hợp & chốt 4 luồng

Bảng trình GV (mẫu):

| Luồng | Rủi ro (cuối) | Issue đã biết | Bằng chứng | Harness | Chi phí | Đề xuất |
|---|---|---|---|---|---|---|
| L-01 | … | #xxxxx, #yyyyy | link | `VideoResolver.ResolveDirectory` | Thấp | ⭐ |
| L-02 | … | … | … | `EpisodePathParser.Parse` | Thấp | ⭐ |
| L-08 | … | … | … | `StackResolver.Resolve` | Thấp | ⭐ |
| L-05 | … | … | … | `ExternalPathParser.ParseFile` | Trung bình | ⭐ |
| L-03 | … | … | … | `AlbumParser` | Thấp | dự phòng |
| … | | | | | | |

**Tiêu chí đề xuất 4 luồng** (in ra để GV chọn):
1. Rủi ro cao & **có issue thực** (dễ chứng minh "lỗi thật" hoặc "bề mặt dễ lỗi").
2. Harness **dễ** (hàm thuần, ít mock) ⇒ 4 người làm song song không bị nghẽn.
3. **Độc lập nhau** (không trùng entry point) ⇒ mỗi người có 1 `case` riêng trong `Program.cs`, không đụng nhau.
4. Phủ **cả 2 tầng**: ≥ 1 luồng hộp đen (thả file thật vào library) + ≥ 3 luồng hộp trắng (SharpFuzz) — để báo cáo có đa dạng kỹ thuật.

---

## 7. Giai đoạn 2 — Phân tích kiểm thử → kế hoạch & test case (sau khi GV chọn 4 luồng)

> Đây là **Phần E + F** của báo cáo. Mỗi luồng được chọn sẽ có **1 hồ sơ kiểm thử riêng** nhưng dùng chung bộ khung dưới đây.

### 7.1 Khung hồ sơ kiểm thử cho 1 luồng

| Mục | Nội dung |
|---|---|
| **7.1.1 Mô tả luồng** | Trigger → các bước → điểm gọi fuzz target (kèm `file:line`) → kết quả mong đợi |
| **7.1.2 Test model** | Định nghĩa *đối tượng kiểm thử* (hàm parse), *biến đầu vào* (tên file/thư mục/nội dung), *oracle* (3 mức: **crash / treo / sai-kết-quả**), *ràng buộc bất biến* (invariant) |
| **7.1.3 Test scenario** | ≥ 3 nhóm kịch bản theo lớp biến: **hợp lệ điển hình** · **biên** · **bất thường/malicious** (Unicode, ký tự đặc biệt, độ dài cực đại, regex-bomb, path traversal) |
| **7.1.4 Test case** | Bảng: `TC-ID · precondition · input (mẫu cụ thể) · bước thực thi · expected result / invariant · oracle dùng · hướng tự động hoá` |
| **7.1.5 Seed corpus** | ≥ 5 file seed cho `Testcases/<Target>/` — lấy từ: tên thật của bài học + lỗi đã biết trên issue + biên tự sinh |
| **7.1.6 Kỳ vọng về kết quả** | Nếu **không** tìm được bug → phải chứng minh **coverage/threshold** (đề bài Phần G) |
| **7.1.7 RCA template** | Nếu tìm được bug: reproducer tối thiểu + stack + đề xuất fix + mức độ nghiêm trọng |

### 7.2 Mẫu bảng test case (dùng chung cho cả 4 luồng)

| TC-ID | Precondition | Input | Bước | Expected / Invariant | Oracle |
|---|---|---|---|---|---|
| `L02-TC-01` | `NamingOptions` mặc định; không cần server | `"Show.S01E02.1080p.mkv"` | `EpisodePathParser.Parse(path, false)` | `Success=true`, `SeasonNumber=1`, `EpisodeNumber=2`, `SeriesName="Show"` | không crash |
| `L02-TC-07` | idem | chuỗi 20 000 ký tự `a` + `.mkv` | idem | kết thúc < 1 s, không treo | **timeout 1 s** |
| `L02-TC-12` | idem | `"Show.S01E02." + "a".Repeat(4000) + "!"` | idem | không treo (kiểm tra ReDoS) | **timeout** |
| `L06-TC-03` | idem | `"Movie (1999) [1080p][x264].mkv"` | `VideoResolver.CleanDateTime` | `Name="Movie"`, `Year=1999` | giá trị đúng |
| `L08-TC-05` | 2 file `"Film (2019).mkv"`, `"Film (2020).mkv"` cùng thư mục | danh sách 2 path | `VideoListResolver.Resolve` | 2 phiên bản tách biệt | giá trị đúng |
| … | | | | | |

### 7.3 Thứ tự thực hiện GĐ2

1. Chốt 4 luồng (GV chọn) → cập nhật `pham-vi-fuzz-nap-file-media.md` §5.
2. **Cài hạ tầng & chạy thử 1 target mẫu** (`PathExtensions.TryReplaceSubPath`) để cả nhóm nắm quy trình → *chạy song song với GĐ1 còn dở*.
3. Mỗi thành viên viết hồ sơ §7.1 cho luồng của mình → **review chéo** (đề bài có yêu cầu peer evaluation).
4. Gom seed corpus về 1 thư mục `Testcases/` chung → chạy AFL++ **song song 4 target** (AFL++ hỗ trợ chạy nhiều target cùng lúc).
5. Tổng hợp log/metric → Phần G; đóng gói kèm README (Phần F/H).

---

### 7.0 Hạ tầng cụ thể cho `Emby.Naming` (thiết kế sẵn để GĐ2)

**Vì sao không tái dùng `ref/jellyfin/fuzz/Emby.Server.Implementations.Fuzz`?**
Project đó tham chiếu `MediaBrowser.Controller` (rất nặng) và chỉ có 2 target không liên quan. Với `Emby.Naming` cần **project mới, nhẹ**, để 4 thành viên build song song không nghẽn.

```
ref/jellyfin/fuzz/Emby.Naming.Fuzz/           ← project MỚI (nhẹ)
├── Emby.Naming.Fuzz.csproj   net10.0 · ProjectReference ../../Emby.Naming/Emby.Naming.csproj · PackageReference SharpFuzz
├── Program.cs                switch(args[0]) { case "EpisodePathParser.Parse": … }
├── Testcases/
│   ├── EpisodePathParser.Parse/     seed1.txt … seedN.txt
│   ├── SeriesPathParser.Parse/      …
│   ├── SeasonPathParser.Parse/      …
│   ├── VideoResolver.CleanDateTime/ …
│   ├── CleanStringParser.TryClean/  …
│   ├── AlbumParser/                 …
│   ├── AudioBookListResolver.Resolve/ …
│   └── …
└── fuzz.sh
```

**Mẫu `Program.cs`** (theo đúng mẫu upstream `ref/jellyfin/fuzz/Emby.Server.Implementations.Fuzz/Program.cs`):

```csharp
using Emby.Naming.Common;
using Emby.Naming.TV;
using SharpFuzz;

namespace Emby.Naming.Fuzz;

public static class Program
{
    public static void Main(string[] args)
    {
        switch (args[0])
        {
            case "EpisodePathParser.Parse":
                Run(data => new EpisodePathParser(NamingOptions.Default).Parse(data, false));
                return;
            case "SeriesPathParser.Parse":
                Run(data => new SeriesPathParser(NamingOptions.Default).Parse(data, false));
                return;
            case "VideoResolver.CleanDateTime":
                Run(data => VideoResolver.CleanDateTime(data, out _, out _));
                return;
            // … 1 case / 1 luồng / 1 file riêng (Harness/<Luong>.cs)
            default: throw new ArgumentException($"Unknown fuzzing function: {args[0]}");
        }
    }

    private static void Run(Action<string> action) => Fuzzer.OutOfProcess.Run(action);
}
```

**Mẫu `fuzz.sh`** (bám sát upstream, chỉ đổi tên dll):

```sh
#!/bin/sh
set -e
dotnet build -c Release ../../Emby.Naming/Emby.Naming.csproj --output bin
sharpfuzz bin/Emby.Naming.dll          # sinh harness libFuzzer cho toàn bộ hàm public
cp bin/Emby.Naming.dll .
dotnet build
mkdir -p Findings
AFL_SKIP_BIN_CHECK=1 afl-fuzz -i "Testcases/$1" -o "Findings/$1" -t 5000 \
  ./bin/Debug/net10.0/Emby.Naming.Fuzz "$1"
```

> `-t 5000` = **ngân sách 5 000 ms / lần chạy** ⇒ đây chính là **oracle thời gian** để phát hiện ReDoS (khoảng trống G-1/G-2/G-3/G-6). Hạ xuống `2000` cho các target có nghi vấn ReDoS.

**Quy tắc chống conflict (4 người làm song song)**:
> Mỗi luồng = **1 file riêng** `Harness/<Luong>.cs` + **1 thư mục Testcases riêng**. File `Program.cs` chỉ có `switch` gọi tới 1 hàm của mỗi file ⇒ **không ai cần sửa cùng 1 dòng code**.

---

## 8. Deliverables

| # | File | Nội dung | Giai đoạn |
|---|---|---|---|
| D1 | `docs/ke-hoach-chon-luong-fuzz.md` (file này) | kế hoạch | GĐ1 (đang làm) |
| D2 | `docs/luong-fuzz-danh-gia-rui-ro.md` | bảng luồng ứng viên + điểm rủi ro sơ bộ + bằng chứng issue + đề xuất 4 luồng | GĐ1 |
| D3 | `docs/ke-hoach-kiem-thu-theo-luong.md` | kế hoạch kiểm thử chi tiết cho 4 luồng đã chọn | GĐ2 |
| D4 | `docs/test-case-theo-luong.md` | bảng test case (TC) cho 4 luồng | GĐ2 |
| D5 | `fuzz/` (fork `ref/jellyfin/fuzz` hoặc repo riêng của nhóm) | harness + 4 `case` mới + seed corpus | GĐ2 |
| D6 | `README.md` (repo nhóm) | lệnh cài AFL++/SharpFuzz, lệnh chạy từng target, seed data | GĐ2 |

---

## 9. Rủi ro & giảm thiểu

| Rủi ro | Xác suất | Giảm thiểu |
|---|---|---|
| **Giới hạn rate-limit GitHub** (10 search/phút) | Cao | gộp truy vấn theo `OR`, cache kết quả vào file, ưu tiên truy vấn có hiệu quả cao |
| **Số luồng "đủ tin cậy" < 4** sau khi kiểm chứng issue | Trung bình | mở rộng phạm vi (optional) sang nhóm B/C/G; hoặc tách L-08 khỏi L-01; hoặc chấp nhận luồng có bằng chứng yếu nhưng **có cơ sở trong mã** (ghi rõ mức độ) |
| **Harness không chạy được** trên máy Windows của nhóm (AFL++ cần Linux/WSL) | Trung bình | kiểm tra sớm ở bước 2; phương án dự phòng: `SharpFuzz` in-process + `libFuzzer`/`Zzuf` trên WSL, hoặc `AFL++` trong Docker |
| **Mỗi thành viên sửa cùng 1 file `Program.cs`** → conflict | Cao | mỗi luồng 1 file harness riêng (`Harness/<Luong>.cs`) + 1 file điều phối; quy tắc: **mỗi người chỉ thêm 1 `case` ở file riêng** |
| **Hậu quả "không tìm được bug"** | Trung bình | chuẩn bị sẵn **tiêu chí chứng minh coverage/threshold** (Phần G) ngay từ GĐ2 |
| **Phạm vi trôi** sang nhiều module khác | Trung bình | giữ nguyên nguyên tắc "1 fuzz target = `Emby.Naming`"; mọi mở rộng phải được GV chấp thuận và ghi rõ trong báo cáo |

---

## 10. Ước lượng thời gian & đánh giá môi trường thực tế

### 10.1 Khảo sát môi trường máy nhóm (đã kiểm tra 2026-10-21)

| Hạng mục | Kết quả | Đánh giá |
|---|---|---|
| **.NET SDK** | `9.0.315` + `10.0.402` ✔ | ✅ Đủ — `Emby.Naming.csproj` & project fuzz đều target `net10.0` |
| **Docker CLI** | `29.8.2` ✔ | ⚠️ **Daemon chưa chạy** (Docker Desktop chưa start) |
| **WSL2** | Đã cài, nhưng **chỉ có distro `docker-desktop`** (đang Stopped) — **chưa có Ubuntu/Debian** | ⚠️ Cần cài thêm distro để `apt install afl++` |
| **AFL++ trên PATH** | ❌ Không có | ⚠️ Bắt buộc cài |

### 10.2 Ba phương án chạy AFL++ (khuyến nghị theo thứ tự)

| # | Phương án | Cách làm | Ưu | Nhược |
|---|---|---|---|---|
| **1 (khuyến nghị)** | **Docker Desktop** | Start Docker Desktop → build image `FROM aflplusplus/aflplusplus` + `mcr.microsoft.com/dotnet/sdk:10.0` | Không cài gì vào host; môi trường tái lập được; chạy 4 target song song dễ | Cần Docker Desktop chạy; build image lần đầu chậm |
| **2** | **WSL2 + Ubuntu** | `wsl --install -d Ubuntu` → `sudo apt install afl++ clang make` → `dotnet tool install --global SharpFuzz.CommandLine` | AFL++ hiệu năng tốt nhất; gần môi trường upstream | Tốn thời gian cài đặt ban đầu |
| **3 (dự phòng)** | **Không có AFL++** | Chỉ dùng **SharpFuzz in-process** + corpus replay trong `dotnet test`; hoặc dùng `Zzuf` | Không cần C compiler | **Không đạt yêu cầu "fuzzing" của K09** ⇒ chỉ dùng để tái hiện lỗi đã biết |

> **Khuyến nghị**: phương án **1** cho nhóm (mỗi thành viên 1 container, `docker compose` chạy 4 target song song).
> **Việc cần làm ngay (1 giờ, làm chung cho cả nhóm)**: start Docker Desktop → build 1 image mẫu → chạy thử `Emby.Server.Implementations.Fuzz` với target `PathExtensions.TryReplaceSubPath` để xác nhận pipeline hoạt động ⇒ **"hạ tầng" đã chứng minh trước khi chia luồng**.

### 10.3 Ước lượng thời gian

| Hạng mục | Thời gian |
|---|---|
| GĐ1 — Bước 1–2 (truy vết call-path, dựng bảng luồng) | 0.5 ngày *(đã xong sơ bộ)* |
| GĐ1 — Bước 3 (rubric + chấm điểm sơ bộ) | 0.25 ngày *(đã xong sơ bộ)* |
| GĐ1 — Bước 4 (kiểm chứng issue tracker, ~9 nhóm truy vấn) | 0.5 ngày |
| GĐ1 — Bước 5 (bảng tổng hợp, trình GV chọn 4 luồng) | 0.25 ngày |
| GĐ2 — hồ sơ kiểm thử 4 luồng (mỗi người ~0.75 ngày, chạy song song) | 1 ngày (song song) |
| GĐ2 — harness + seed corpus + chạy AFL++ | 1 ngày |
| GĐ2 — tổng hợp log/metric, Phần G, README | 0.5 ngày |

---

## 11. Câu hỏi cần GV/nhóm chốt

### 11.1 Đã chốt (2026-10-21)

| # | Câu hỏi | Quyết định |
|---|---|---|
| 1 | Fuzz target nào là "đã có"? | ✅ **`Emby.Naming`** — bộ parser tên file/thư mục media (khớp `bao-cao-giua-ky.md` §5.2) |
| 2 | "Luồng" theo nghĩa nào? | ✅ **Luồng nghiệp vụ end-to-end** (C1–C4, §2.3) |
| 4 | Môi trường chạy harness? | ✅ **Linux / WSL / Docker** — khảo sát cụ thể ở §10.1, khuyến nghị Docker Desktop |
| 6 | Định dạng đầu ra? | ✅ **Markdown trong `docs/`** theo quy ước hiện tại |

### 11.2 Còn đang chờ

| # | Câu hỏi | Ghi chú |
|---|---|---|
| **3** | **GV chọn 4 luồng** trong 8 luồng ứng viên | Menu đầy đủ: `luong-fuzz-danh-gia-rui-ro.md` §2 (L-01…L-08) + §3 (điểm & bằng chứng) + §4 (đề xuất). **Đề xuất: L-02 / L-06 / L-04 / L-03.** |
| **5** | Mức độ bằng chứng bắt buộc cho mỗi luồng? | Phương án đề xuất: **không bắt buộc** — nhưng mỗi luồng nên có **≥ 1 issue neo** (đã có sẵn cho L-02/03/04/06) **+ 1 khoảng trống** để tìm lỗi mới (G-1…G-6, `luong-fuzz-danh-gia-rui-ro.md` §5) |

### 11.3 Câu hỏi mở (không chặn tiến độ)

| # | Câu hỏi | Ghi chú |
|---|---|---|
| 7 | Có được phép **mở rộng phạm vi** sang nhóm B/C/G (phụ đề, NFO/XML, backup) không, nếu GV muốn thêm luồng? | Chỉ cần khi GV chọn < 4 luồng từ `Emby.Naming` — nhưng hiện **đã đủ 8** |
| 8 | Phiên bản chuẩn để tra cứu issue: `v12.2` (theo tài liệu) hay `v12.0-rc7` (theo checkout local)? | **Khuyến nghị: `v12.2`** — checkout local `ref/jellyfin` đang ở `a45d1415d4` (`v12.0-rc7-250-ga45d1415d4`) ⇒ **cần `git fetch` + checkout `v12.2`** trước khi viết test case, nếu không sẽ khớp với issue mới nhất (vd #18162, #18396 mở năm 2026) |

---

## 12. Tài liệu tham chiếu

- `docs/xac-dinh-fuzz-target.md` — chọn fuzz target (nhóm A–K), §4 quy trình chọn, §5 shortlist, §6 hạ tầng.
- `docs/pham-vi-fuzz-nap-file-media.md` — scope đã sát định (hộp đen trước → hộp trắng), §5 danh sách giữ/mở.
- `docs/tim-kiem-issue-phan-dinh.md` — bài học tra cứu issue tracker & tiêu chí phân định lỗi/tính năng.
- `docs/bao-cao-giua-ky.md` mục 5.2, 6.5 — fuzz target đã trình bày & thiết kế harness.
- `ref/jellyfin/fuzz/` — hạ tầng SharpFuzz + AFL++ (`Program.cs`, `fuzz.sh`, `Testcases/`).
- `ref/jellyfin/Emby.Naming/` — mã nguồn fuzz target (51 file).
- `ref/jellyfin/Emby.Server.Implementations/Library/Resolvers/**` — các resolver hiện thực luồng.
