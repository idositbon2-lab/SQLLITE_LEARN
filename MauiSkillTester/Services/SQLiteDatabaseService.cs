using SQLite;
using Models;
using MauiSkillTester;

namespace Services;

/// <summary>
/// מימוש שירות בסיס הנתונים SQLite באמצעות SQLiteAsyncConnection
/// </summary>
public class SQLiteDatabaseService : IDatabaseService
{
    private SQLiteAsyncConnection? _connection;
    private readonly SemaphoreSlim _initializeGate = new(1);
    private readonly string _databasePath;
    private readonly SQLiteOpenFlags _flags;

    /// <summary>
    /// בנאי ברירת מחדל המשתמש בקבועי התצורה הרשמיים
    /// </summary>
    public SQLiteDatabaseService() : this(Constants.DatabasePath, Constants.Flags)
    {
    }

    /// <summary>
    /// בנאי המאפשר הזרקת נתיב ודגלים מותאמים (למשל עבור בדיקות יחידה)
    /// </summary>
    public SQLiteDatabaseService(string databasePath, SQLiteOpenFlags flags = Constants.Flags)
    {
        _databasePath = databasePath;
        _flags = flags;
    }

    /// <summary>
    /// אתחול עצל (Lazy Initialization) - יצירת החיבור והטבלאות רק בפנייה הראשונה
    /// </summary>
    public async Task InitializeAsync()
    {
        await _initializeGate.WaitAsync();
        try
        {
            if (_connection != null)
                return;

            _connection = new SQLiteAsyncConnection(_databasePath, _flags);
            await _connection.CreateTableAsync<Playlist>();
            await _connection.CreateTableAsync<VideoItem>();
            await _connection.RunInTransactionAsync(db =>
            {
                var columns = db.GetTableInfo("Users");
                bool migrate = columns.Any(column => column.Name == "Id");
                if (migrate)
                    db.Execute("ALTER TABLE Users RENAME TO UsersLegacy");

                db.Execute("""
                    CREATE TABLE IF NOT EXISTS Users (
                        UserId INTEGER PRIMARY KEY AUTOINCREMENT,
                        Username TEXT NOT NULL COLLATE NOCASE UNIQUE,
                        UserPassword TEXT NOT NULL,
                        UserRole TEXT NOT NULL DEFAULT 'Customer' CHECK (UserRole IN ('Admin', 'Customer')),
                        Email TEXT NOT NULL DEFAULT ''
                    )
                    """);

                if (migrate)
                {
                    db.Execute("""
                        INSERT INTO Users (UserId, Username, UserPassword, UserRole, Email)
                        SELECT Id, Username, Password, Role, Email FROM UsersLegacy
                        """);
                    db.Execute("DROP TABLE UsersLegacy");
                }
            });

            await SeedInitialDataAsync();
        }
        catch
        {
            _connection = null;
            throw;
        }
        finally
        {
            _initializeGate.Release();
        }
    }

    private async Task SeedInitialDataAsync()
    {
        if (_connection == null) return;

        var existingPlaylists = await _connection.Table<Playlist>().CountAsync();
        if (existingPlaylists == 0)
        {
            var playlist1 = new Playlist
            {
                Name = "מדריכי .NET MAUI",
                Description = "סרטונים וקורסים לפיתוח אפליקציות מובייל ודסקטופ",
                CreatedAt = DateTime.Now
            };

            var playlist2 = new Playlist
            {
                Name = "מוזיקה לריכוז ולתכנות",
                Description = "פלייליסט של מוזיקת Lo-Fi לפיתוח",
                CreatedAt = DateTime.Now
            };

            await _connection.InsertAsync(playlist1);
            await _connection.InsertAsync(playlist2);

            var video1 = new VideoItem
            {
                PlaylistId = playlist1.Id,
                Title = "מבוא ל-.NET MAUI ב-10 דקות",
                Url = "https://www.youtube.com/watch?v=k_n7qM905e4",
                ChannelName = "dotnet",
                DurationMinutes = 12,
                IsWatched = true,
                Notes = "סרטון פתיחה מעולה להבנת מבנה הפרויקט ו-XAML",
                CreatedAt = DateTime.Now
            };

            var video2 = new VideoItem
            {
                PlaylistId = playlist1.Id,
                Title = "שימוש ב-SQLite ו-MVVM ב-MAUI",
                Url = "https://www.youtube.com/watch?v=F_fKzS2U6Lw",
                ChannelName = "Gerald Versluis",
                DurationMinutes = 18,
                IsWatched = false,
                Notes = "מדריך שלב אחר שלב לעבודה עם בסיסי נתונים",
                CreatedAt = DateTime.Now
            };

            var video3 = new VideoItem
            {
                PlaylistId = playlist2.Id,
                Title = "Lo-Fi Beats to Code/Relax to",
                Url = "https://www.youtube.com/watch?v=jfKfPfyJRdk",
                ChannelName = "Lofi Girl",
                DurationMinutes = 60,
                IsWatched = false,
                Notes = "מוזיקת רקע מצוינת בזמן כתיבת קוד",
                CreatedAt = DateTime.Now
            };

            await _connection.InsertAsync(video1);
            await _connection.InsertAsync(video2);
            await _connection.InsertAsync(video3);
        }
        // שלב 4ב: יצירת משתמש מנהל ראשוני אם אין משתמשים קיימים 
        var count = await _connection.Table<User>().CountAsync();
        if (count == 0)
        {
            await _connection.InsertAsync(new User
            {
                Username = "admin",
                Password = "123", // בפרויקט אמיתי נצפין, לסטודנטים זה מספיק
                Email = "admin@playlist.com",
                Role = "Admin"
            });
        }
    }

    #region פעולות משתמש (Users Login / Register)
    // שלב 5: הוספת פונקציות CRUD עבור משתמשים (Users CRUD login q register)
    // שליפת משתמש לפי שם משתמש (עבור ה-Login)
    public async Task<User> GetUserAsync(string username)
    {
        await InitializeAsync();
        return await _connection!.Table<User>()
                              .Where(u => u.Username == username)
                              .FirstOrDefaultAsync();
    }

    public async Task<User> ValidateUserAsync(string username, string password)
    {
        await InitializeAsync();

        // מסד הנתונים מחפש שורה שבה גם השם וגם הסיסמה תואמים במדויק
        return await _connection!.Table<User>()
                                 .Where(u => u.Username == username
                                          && u.Password == password)
                                 .FirstOrDefaultAsync();
    }
    // בדיקה האם שם המשתמש כבר קיים במערכת (למניעת כפילויות)
    public async Task<bool> DoesUserExistAsync(string username)
    {
        await InitializeAsync();

        // סופר כמה משתמשים קיימים עם השם הזה (0 או 1)
        var count = await _connection!.Table<User>()
                                      .Where(u => u.Username == username)
                                      .CountAsync();

        // אם נמצאה שורה אחת או יותר, מחזיר true (המשתמש קיים)
        return count > 0;
    }


    // תיקון: פונקציית רישום משתמש חדש עם בדיקה אם שם המשתמש תפוס
    //// רישום משתמש חדש (כולל בדיקה ששם המשתמש אינו תפוס)
    //public async Task<bool> RegisterUserAsync(User user)
    //{
    //    await InitializeAsync();

    //    // בדיקה מקדימה ב-LINQ למניעת קריסת האפליקציה בגלל אילוץ ה-[Unique]
    //    var existingUser = await GetUserAsync(user.Username);
    //    if (existingUser != null)
    //    {
    //        return false; // שם המשתמש כבר קיים
    //    }

    //    var result = await _connection!.InsertAsync(user);
    //    return result > 0;
    //}

    public async Task<bool> RegisterUserAsync(User user)
    {
        await InitializeAsync();

        // שימוש במתודה הבוליאנית החדשה לקריאות מקסימלית
        bool exists = await DoesUserExistAsync(user.Username);
        if (exists)
        {
            return false; // שם המשתמש תפוס, הרישום נכשל
        }

        // אם השם פנוי - נשמור את המשתמש החדש
        user.Role = "Customer";
        var result = await _connection!.InsertAsync(user, "OR IGNORE");
        return result > 0;
    }



    #endregion

    #region פעולות פלייליסטים (Playlists CRUD)

    public async Task<List<Playlist>> GetPlaylistsAsync()
    {
        await InitializeAsync();
        return await _connection!.Table<Playlist>()
                                 .OrderByDescending(p => p.CreatedAt)
                                 .ToListAsync();
    }

    public async Task<Playlist?> GetPlaylistByIdAsync(int id)
    {
        await InitializeAsync();
        return await _connection!.Table<Playlist>()
                                 .Where(p => p.Id == id)
                                 .FirstOrDefaultAsync();
    }

    public async Task<int> SavePlaylistAsync(Playlist playlist)
    {
        await InitializeAsync();
        if (playlist.Id != 0)
        {
            // עדכון רשומה קיימת (Update)
            return await _connection!.UpdateAsync(playlist);
        }
        else
        {
            // הוספת רשומה חדשה (Insert)
            return await _connection!.InsertAsync(playlist);
        }
    }

    public async Task<int> DeletePlaylistAsync(Playlist playlist)
    {
        await InitializeAsync();
        // מחיקת כל הסרטונים השייכים לפלייליסט (Cascade Delete)
        await _connection!.Table<VideoItem>()
                          .Where(v => v.PlaylistId == playlist.Id)
                          .DeleteAsync();

        // מחיקת הפלייליסט עצמו
        return await _connection!.DeleteAsync(playlist);
    }

    #endregion

    #region פעולות סרטונים (Videos CRUD)

    public async Task<List<VideoItem>> GetAllVideosAsync()
    {
        await InitializeAsync();
        return await _connection!.Table<VideoItem>()
                                 .OrderByDescending(v => v.CreatedAt)
                                 .ToListAsync();
    }

    public async Task<List<VideoItem>> GetVideosByPlaylistAsync(int playlistId)
    {
        await InitializeAsync();
        // שימוש באינדקס על PlaylistId לשליפה מהירה
        return await _connection!.Table<VideoItem>()
                                 .Where(v => v.PlaylistId == playlistId)
                                 .OrderByDescending(v => v.CreatedAt)
                                 .ToListAsync();
    }

    public async Task<VideoItem?> GetVideoByIdAsync(int id)
    {
        await InitializeAsync();
        return await _connection!.Table<VideoItem>()
                                 .Where(v => v.Id == id)
                                 .FirstOrDefaultAsync();
    }

    public async Task<int> SaveVideoAsync(VideoItem video)
    {
        await InitializeAsync();
        if (video.Id != 0)
        {
            // עדכון רשומה קיימת (Update)
            return await _connection!.UpdateAsync(video);
        }
        else
        {
            // הוספת רשומה חדשה (Insert)
            return await _connection!.InsertAsync(video);
        }
    }

    public async Task<int> DeleteVideoAsync(VideoItem video)
    {
        await InitializeAsync();
        return await _connection!.DeleteAsync(video);
    }

    public async Task<int> ToggleWatchedAsync(VideoItem video)
    {
        await InitializeAsync();
        video.IsWatched = !video.IsWatched;
        return await _connection!.UpdateAsync(video);
    }

    #endregion

    #region שאילתות אגרגציה וסטטיסטיקה (SQL Aggregations)

    public async Task<PlaylistStats> GetPlaylistStatsAsync(int playlistId)
    {
        await InitializeAsync();

        // 1. ספירת סך כל הסרטונים בפלייליסט
        int totalVideos = await _connection!.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Videos WHERE PlaylistId = ?", playlistId);

        // 2. ספירת סרטונים שנצפו
        int watchedVideos = await _connection!.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Videos WHERE PlaylistId = ? AND IsWatched = 1", playlistId);

        // 3. סכימת סך כל דקות הצפייה תוך הגנה מפני NULL בעזרת COALESCE
        int totalDuration = await _connection!.ExecuteScalarAsync<int>(
            "SELECT COALESCE(SUM(DurationMinutes), 0) FROM Videos WHERE PlaylistId = ?", playlistId);

        return new PlaylistStats
        {
            PlaylistId = playlistId,
            TotalVideos = totalVideos,
            WatchedVideos = watchedVideos,
            TotalDurationMinutes = totalDuration
        };
    }

    #endregion

    #region חיפוש ומיון מתקדם (Advanced SQL Search & Dynamic Sorting)

    public async Task<List<VideoItem>> GetFilteredVideosAsync(
        int playlistId,
        string? searchQuery = null,
        bool onlyUnwatched = false,
        VideoSortOption sortBy = VideoSortOption.NewestFirst)
    {
        await InitializeAsync();

        var sqlBuilder = new System.Text.StringBuilder("SELECT * FROM Videos WHERE PlaylistId = ?");
        var parameters = new List<object> { playlistId };

        // 1. הוספת תנאי סינון סרטונים שלא נצפו
        if (onlyUnwatched)
        {
            sqlBuilder.Append(" AND IsWatched = 0");
        }

        // 2. הוספת תנאי חיפוש טקסטואלי מרובה-שדות עם מילוט תווים מיוחדים (LIKE ESCAPE)
        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            // מילוט תווי Wildcard כדי שייחשבו כתווים מילוליים ולא כפקודות
            string escaped = searchQuery.Trim()
                .Replace("/", "//")
                .Replace("%", "/%")
                .Replace("_", "/_");

            string pattern = $"%{escaped}%";

            sqlBuilder.Append(" AND (Title LIKE ? ESCAPE '/' OR ChannelName LIKE ? ESCAPE '/' OR Notes LIKE ? ESCAPE '/')");
            parameters.Add(pattern);
            parameters.Add(pattern);
            parameters.Add(pattern);
        }

        // 3. הוספת תנאי מיון דינמי (Dynamic ORDER BY)
        string orderByClause = sortBy switch
        {
            VideoSortOption.ShortestFirst => " ORDER BY DurationMinutes ASC, CreatedAt DESC",
            VideoSortOption.LongestFirst => " ORDER BY DurationMinutes DESC, CreatedAt DESC",
            VideoSortOption.Alphabetical => " ORDER BY Title COLLATE NOCASE ASC",
            _ => " ORDER BY CreatedAt DESC"
        };

        sqlBuilder.Append(orderByClause);

        return await _connection!.QueryAsync<VideoItem>(sqlBuilder.ToString(), parameters.ToArray());
    }

    #endregion
}
