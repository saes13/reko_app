using SQLite;

namespace REKO.Classes;

public class DatabaseService
{
    private readonly SQLiteAsyncConnection _database;

    public DatabaseService(string dbPath)
    {
        _database = new SQLiteAsyncConnection(dbPath);
        _database.CreateTableAsync<User>().Wait();
        _database.CreateTableAsync<FocusSession>().Wait();
    }

    // CRUD de Usuarios
    public Task<int> InsertUserAsync(User user) => _database.InsertAsync(user);
    public Task<User> GetUserAsync(string username, string password) =>
        _database.Table<User>().FirstOrDefaultAsync(u => u.Username == username && u.Password == password);

    // Sesiones de enfoque
    public Task<int> InsertFocusSessionAsync(FocusSession session) => _database.InsertAsync(session);
    public Task<List<FocusSession>> GetUserSessionsAsync(int userId) =>
        _database.Table<FocusSession>().Where(s => s.UserId == userId).ToListAsync();
}

// Modelo Usuario
public class User
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Username { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }
}

// Modelo Sesión de enfoque
public class FocusSession
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateTime StartTime { get; set; }
    public int DurationMinutes { get; set; }
}
