# Sát định phạm vi Fuzz Testing — Hướng HỘP ĐEN: Nạp file media vào thư viện

> **Kế thừa**: kết quả Giai đoạn 1 (`tim-kiem-issue-phan-dinh.md`) — hành vi session/nhiều tab là **by design**, nên **toàn bộ nhóm module phiên/playback bị loại khỏi fuzz**. Phạm vi fuzz được sát định lại theo hướng **hộp đen trước**, xuất phát từ **bề mặt "Nạp file media vào thư viện"** (hàng 5 của shortlist hộp đen, `xac-dinh-fuzz-target.md` §10), sau đó truy gốc (RCA) sang **hộp trắng nhóm A — `Emby.Naming`**.
> **Đề tài**: R14 — `jellyfin/jellyfin` · **Kỹ thuật**: K09 — Fuzz Testing · **Bản pin**: `v12.2`.
> Đây là deliverable D3 của kế hoạch `ke-hoach-phan-dinh-loi-va-dat-lai-fuzz-scope.md`.

---

## 1. Vì sao chọn bề mặt "Nạp file media vào thư viện"

| Lý do | Chi tiết |
|---|---|
| **Input không tin cậy, người dùng kiểm soát hoàn toàn** | Tên file, tên thư mục, cấu trúc cây thư mục và **nội dung file** trong thư viện media đều đến từ người dùng (kể cả ổ mạng/NAS). Kẻ tấn công/thực nghiệm viên thả file vào thư mục là xong — không cần biết credentials API. |
| **Trùng đúng ưu tiên K09** | "Nạp file" là **import** theo đúng định nghĩa đề bài; tên file còn là **đầu vào trực tiếp của parser** (`Emby.Naming`). |
| **Oracle hộp đen rõ nét** | Server **crash/khởi động lại**, scan treo (CPU pinned, không kết thúc), HTTP 5xx trong lúc refresh, log `ERR` hàng loạt, item "ma"/sai metadata, thư mục bị "nuốt". Không cần sanitizer vẫn quan sát được. |
| **Chạm vào nhiều parser cùng lúc (điểm mạnh của hộp đen)** | Một lần quét thư viện sẽ lần lượt đi qua: liệt kê file → **parse tên** (`Emby.Naming`) → **probe nội dung bằng ffprobe** (ngoài tiến trình) → ghi DB (EF/SQLite) → sinh ảnh/chapter. Một corpus tồi tệ có thể đồng thời kích hoạt lỗi ở **Nhiều nhóm A–K**. |
| **Kết nối tự nhiên sang hộp trắng** | Crash/hang trong lúc scan thường **ổn định và tái hiện được** (cùng tên file ⇒ cùng đường parse) ⇒ rất dễ thu hẹp về **hàm parse cụ thể** để viết harness SharpFuzz (nhóm A). |

Bề mặt này **không** phụ thuộc vào logic phiên đã bị loại ở Giai đoạn 1, và **không** đụng FFmpeg engine (chỉ quan sát hành vi server khi ffprobe fail — ffprobe là oracle phụ, không phải target).

---

## 2. Luồng server khi "nạp file media" (đối chiếu code v12.2 local)

```mermaid
flowchart LR
    A["Thư mục media<br/>(do ta kiểm soát)"] --> B["LibraryMonitor<br/>Emby.Server.Implementations/IO/LibraryMonitor.cs<br/>(watch + debounce)"]
    B --> C["Refresh Library<br/>POST /Library/Refresh<br/>(LibraryController.cs:337)"]
    C --> D["Resolvers<br/>MovieResolver / SeriesResolver /<br/>EpisodeResolver / AudioResolver …"]
    D --> E["Emby.Naming<br/>VideoResolver.ResolveFile/Resolve<br/>VideoListResolver.Resolve<br/>EpisodePathParser.Parse<br/>SeasonPathParser.Parse / SeriesPathParser.Parse<br/>StackResolver / StubResolver / CleanStringParser"]
    D --> F["ffprobe (MediaEncoding)<br/>— tiến trình ngoài, KHÔNG fuzz"]
    E --> G["EF Core → SQLite"]
    F --> G
```

- **`LibraryMonitor`** (`ref/jellyfin/Emby.Server.Implementations/IO/LibraryMonitor.cs:20`): watch các thư mục library, tự kích hoạt khi file đổi → **ta chỉ cần thả file vào là trigger** (không bắt buộc gọi API).
- **Refresh thủ công**: `POST /Library/Refresh` (`Jellyfin.Api/Controllers/LibraryController.cs:337`) — dùng để **reset trạng thái** giữa các lượt corpus.
- **Điểm gọi `Emby.Naming`** (bằng chứng trong code): `BaseVideoResolver` gọi `VideoResolver.ResolveDirectory/Resolve` và `VideoResolver.IsVideoFile` (`Emby.Server.Implementations/Library/Resolvers/BaseVideoResolver.cs:103-112`); `MovieResolver` dùng thêm `VideoListResolver` (`MovieResolver.cs:276`); TV dùng `EpisodePathParser/SeasonPathParser/SeriesPathParser`.
→ **Tầng hộp đen (thả file) và tầng hộp trắng (hàm parse) nối với nhau tại chính các entry point này** — chúng là đích RCA.

---

## 3. Thiết kế experiment hộp đen

### 3.1 Môi trường

- Server jellyfin `v12.2` chạy local (đã dựng — xem `trien-khai-moi-truong.md`), **cô lập** (không reverse proxy, không plugin dư thừa).
- Một thư viện **Movies** và một thư viện **TV Shows** (để phủ cả video standalone và cấu trúc series/season).
- Truy cập **log server** (`console` / file log) và monitor CPU/RAM/ PID của tiến trình server.

### 3.2 Biến fuzz — 3 lớp

| Lớp | Biến | Cách sinh | Nguồn input bị tấn công |
|---|---|---|---|
| **L1 — Tên file/thư mục** | Tên phim/tập, phần năm, phần mở rộng, ký tự Unicode/đặc biệt, độ dài | **Generator sinh tên** (PowerShell/Python) từ grammar của quy ước đặt tên phim + ký tự bất thường | `VideoResolver`, `CleanStringParser`, `EpisodePathParser`, `SeasonPathParser`, `SeriesPathParser`, `StackResolver`, `StubResolver`, `AudioFileParser` |
| **L2 — Cấu trúc thư mục** | Cây thư mục sâu, số file khổng lồ, trùng tên, path quá dài, symlink (nếu FS cho phép) | Script tạo tree | `VideoListResolver`, `StackResolver`, logic quét của LibraryManager |
| **L3 — Nội dung file** | Byte rác trong container `.mkv/.mp4/.mp3` "hợp lệ giả", file `.mkv` rỗng/mỏng, header đúng body hỏng | **Mutation-based**: `radamsa` / `zzuf` trên seed corpus thật (1 file mp3/mkv nhỏ do tự tạo) | (Indirect) ffprobe fail-handling, MediaSourceManager, đọc file trong repo |

> **Ưu tiên**: **L1 là lõi** vì nó vừa là bề mặt hộp đen (thả file) vừa là **input trực tiếp của fuzz target hộp trắng nhóm A** — kết quả L1 dùng lại luôn làm **seed corpus** cho SharpFuzz. L3 chủ yếu kiểm tra **sự chịu lỗi** của luồng quét (ffprobe crash là lỗi của tiến trình ngoài — **ngoài phạm vi**, chỉ ghi nhận nếu server xử lý lỗi không đúng).

### 3.3 Kịch bản chạy (mỗi lượt corpus)

1. **Dọn**: dừng server (hoặc chờ debounce), dọn thư mục library về corpus `00_seed`.
2. **Thả corpus** `NN_...` vào thư mục (mỗi corpus 20–200 file để dễ khoanh vùng).
3. **Chạy server / gọi `POST /Library/Refresh`**; bật stopwatch.
4. **Quan sát oracle** (§3.4) trong suốt scan + 60s sau.
5. **Nếu có tín hiệu**: thu hẹp corpus (binary search file) → **minimized reproducer** = tập file/tên nhỏ nhất gây lỗi.
6. **RCA**: reproducer là **tên file/thư mục** → gọi trực tiếp hàm `Emby.Naming` tương ứng bằng harness SharpFuzz (§4) để tìm точ lệch (crash/hang/exception). Reproducer là **nội dung file** → ghi nhận边界 ffprobe/library-scan, không thuộc nhóm A.

### 3.4 Oracle (tiêu chí "lỗi")

| Oracle | Cách đo | Ý nghĩa |
|---|---|---|
| **Server crash / PID đổi / container restart** | theo dõi PID + log `Main: Shutdown` | Lỗi nghiêm trọng nhất — exception không được bắt trong luồng quét |
| **Scan treo / không kết thúc** | quá N phút (ví dụ 5× thời gian corpus seed) mà chưa `Library refresh completed`; CPU pinned | Hang/vòng lặp trong parser hoặc resolver |
| **HTTP 5xx khi refresh/duyệt item** | log `ExceptionMiddleware: Error processing request` + curl lại endpoint Items | Exception lộ ra ngoài |
| **Log `ERR`/`WRN` bất thường hàng loạt** | grep log theo corpus | Early-warning, có thể là "gần lỗi" |
| **Kết quả quét sai** (item ma, metadata lệch, item biến mất) | so sánh API `/Items` trước/sau | Sai chức năng (không crash) — mức thấp hơn, ghi nhận |
| **RAM phình theo corpus** | đo before/after | DoS tiềm tàng (ví dụ entity expansion XML NFO nếu có) |

> **Lưu ý false positive**: ffprobe log `ERR` với file rác là **bình thường** (server tự chịu). Chỉ coi là tín hiệu khi **tiến trình server** chết/treo hoặc exception trong mã Jellyfin.

### 3.5 Corpus seed ban đầu (L1 — gợi ý cụ thể cho `Emby.Naming`)

| Nhóm seed | Ví dụ tên file (`.mkv`) | Mục tiêu |
|---|---|---|
| Phim chuẩn | `The Matrix (1999).mkv`, `Inception (2010) [1080p].mkv` | baseline hợp lệ |
| Series chuẩn | `Show.Name.S01E02.1080p.mkv` trong `Show/Season 1/` | baseline TV |
| Ranh giới năm/version | `Film (9999).mkv`, `Film (0).mkv`, `Film (2024) {imdb-tt123}.mkv`, `Film (2024) part1.mkv` | regex năm, multi-version, stacking |
| Ký tự bất thường | Unicode (Tiếng Việt có dấu, emoji), `{}[]()#!&%$`, quote/kép dấu nháy, leading/trailing space & dot | parser phá vỡ assumptions |
| Kiểu chuỗi | tên **rỗng**, 300+ ký tự, chuỗi lặp `aaaa...`, số thuần `12345.mkv`, hex GUID-like | CleanStringParser, regex DoS |
| Tập/season giả | `Show.S00E00.mkv`, `Show 1x99.mkv`, `Show Season 10 Episode -1.mkv`, `Show - .mkv` | EpisodePathParser, SeasonPathParser |
| Stub/extra/trailer | `movie-cd1.mkv`, `movie-trailer.mkv`, `movie-sample.mkv`, `movie.iso` | StackResolver, StubResolver, ExtraRuleResolver |
| Extension mờ | `file.MKV`, `file.mkv.txt`, `file.mp3.mkv`, `file` (không ext) | IsVideoFile/IsAudioFile |

L2 seed: cây `a/b/c/...` sâu 30 cấp; 5.000 file cùng thư mục; 2 file khác tên nhưng tên chuẩn hoá trùng nhau; đường dẫn dài > 255 ký tự (nếu FS cho).
L3 seed: 1 file `.mp3` và 1 `.mkv` vài KB tự tạo hợp lệ → mutate bằng `radamsa --seed` (100 biến thể/ lượt).

### 3.6 Công cụ

| Thành phần | Công cụ |
|---|---|
| Sinh corpus L1/L2 | script PowerShell/Python (tự viết — grammar + ký tự bất thường) |
| Mutate nội dung L3 | **radamsa** hoặc **zzuf** |
| Trigger & quan sát | `POST /Library/Refresh`; `curl` `/Items`; log server; giám sát PID/CPU (`Get-Process`) |
| Cô lập | thư mục library dedicated cho experiment; snapshot VM/nếu có |

---

## 4. Từ hộp đen → hộp trắng (RCA + fuzz target chính thức)

Khi L1 thu được **minimized reproducer là tên file/thư mục** gây crash/hang/5xx:

1. **Định vị hàm**: reproducer tên phim → `VideoResolver.ResolveFile/Resolve`; tên tập → `EpisodePathParser.Parse` (đường dẫn) hoặc `CleanStringParser.TryClean`; tập tin nhiều → `VideoListResolver.Resolve`; stacking → `StackResolver.ResolveFiles`.
2. **Viết harness SharpFuzz** (theo quy trình `xac-dinh-fuzz-target.md` §6):
   - Thêm `case "Naming.VideoResolver": Run(...)` vào `fuzz/Emby.Server.Implementations.Fuzz/Program.cs` (project fuzz sẵn có đã tham chiếu `MediaBrowser.Controller`; `Emby.Naming` **cần thêm project reference** hoặc tạo project fuzz mới `fuzz/Emby.Naming.Fuzz`).
   - Harness nhận `string data` → gọi trực tiếp entry point với `new NamingOptions()` (chuần, không mock nặng — `Emby.Naming` gần thuần).
   - Seed corpus = chính các tên đã gây tín hiệu ở hộp đen (đã được tối thiểu hoá).
3. **Chạy AFL++/SharpFuzz** → crash/hang trong-process → minimize → đối chiếu với oracle hộp đen để xác nhận **cùng gốc lỗi**.
4. **Đóng vòng**: lỗi crash ở hàm parse → ghi reproducer + stack + đề xuất (nếu cần) — đúng đầu ra K09: *fuzz target + seed corpus + input tái hiện*.

---

## 5. Danh sách scope sát định cuối

### 5.1 GIỮ / MỞ (fuzz scope chính thức)

| Ưu tiên | Hạng mục | Tầng | Ghi chú |
|---|---|---|---|
| **1** | **Nạp file media vào thư viện** — L1 (tên/thư mục) + L2 (cấu trúc) | **Hộp đen** (thả file + refresh + oracle) | **Điểm xuất phát chính thức** (quyết định của nhóm). Corpus L1 = seed cho bước 2. |
| **2** | `Emby.Naming` — `VideoResolver`, `EpisodePathParser`, `SeasonPathParser`, `SeriesPathParser`, `CleanStringParser`, `VideoListResolver`, `StackResolver` | **Hộp trắng** (SharpFuzz + AFL++) | RCA & fuzz sâu trên đúng parser gây lỗi (nhóm A). |
| **3** | L3 — nội dung file mutate (radamsa) | Hộp đen | Quan sát sự chịu lỗi của luồng quét; ffprobe **không** là target. |
| Backlog (mở rộng sau) | JSON Converters (F), `SubtitleEditParser` (B), metadata XML/NFO (C), Backup (G); 3 target sẵn có trong `fuzz/` (J, K) | Hộp trắng | Giữ nguyên shortlist §5 `xac-dinh-fuzz-target.md`; không thuộc luồng chính của đợt này. |

### 5.2 LOẠI (không fuzz) — kèm lý do

| Hạng mục | Lý do loại |
|---|---|
| Session / playback / WebSocket state (toàn bộ §3.3 `TIEN_DO_1.md`) | Kết luận Giai đoạn 1: **by design**, không phải lỗi; hàm trạng thái, không phù hợp fuzz. |
| FFmpeg / ffprobe | Tiến trình ngoài (giữ khuyến nghị sẵn có). |
| SQLite engine, toàn bộ HTTP pipeline | Thư viện ngoài / quá lớn (giữ khuyến nghị sẵn có). |
| SyncPlay | Tính năng đồng bộ chủ động — không liên quan bề mặt input không tin cậy. |

### 5.3 Tiêu chí pass/fail của đợt fuzz (đề xuất trình báo cáo)

- **Pass quy trình** (không phụ thuộc tìm được bug): chạy trọn pipeline hộp đen (sinh corpus → thả file → quan sát oracle → thu hẹp) **và** trọn pipeline hộp trắng (harness → AFL++ ≥ N phút → minimize) trên ít nhất **1 parser nhóm A**.
- **Pass phát hiện**: mỗi tín hiệu oracle phải được quy về được **reproducer tối thiểu + vị trí code** (RCA); crash chỉ được công nhận khi **tái hiện được** bằng reproducer.
- **Fail**: fuzz "mù" không có target/harness (điều đề bài K09 tránh); dùng server thật ngoài local.

---

## 6. Rủi ro & lưu ý

| Rủi ro | Giảm thiểu |
|---|---|
| Số file lớn làm quét chậm → nhiễu oracle "treo" | Chọn ngưỡng timeout theo baseline corpus seed; cô lập CPU/RAM máy chạy |
| File rác khiến ffprobe log ERR dày đặc → khó đọc log | Grep theo cấp độ `ERR` của Jellyfin (loại tiến trình ffprobe); tăng log level đúng chỗ |
| L1 gây tín hiệu nhưng gốc lỗi nằm ở resolver chứ không ở Naming | Quy trình RCA bước 2 kiểm tra stacktrace trước khi gán nhóm A |
| Filesystem OS giới hạn tên (Windows cấm `<>:"/\|?*`) | Bổ sung corpus trên WSL/Linux nếu cần phủ ký tự đó; ghi rõ giới hạn trong báo cáo |
| Đạo đức/phạm vi | Chỉ thả file vào thư viện local do nhóm dựng; không đụng server người khác |

---

## 7. Tài liệu tham chiếu
- `docs/tim-kiem-issue-phan-dinh.md` — kết luận phân định lỗi/tính năng (Giai đoạn 1).
- `docs/xac-dinh-fuzz-target.md` §5, §6, §10 — shortlist, quy trình thêm target, shortlist hộp đen.
- `docs/TIEN_DO_1.md` §3.4–§3.5 — kết luận & định hướng đã cập nhật.
- Code v12.2 local: `LibraryMonitor.cs`, `LibraryController.cs:337`, `BaseVideoResolver.cs:103-112`, `MovieResolver.cs:276`, `Emby.Naming/**`.
