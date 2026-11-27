using SQLite;

namespace Models;

[Table("Users")]
public class User
{
    [PrimaryKey, AutoIncrement, Column("UserId")]
    public int Id { get; set; }

    [Unique, NotNull, Collation("NOCASE")]
    public string Username { get; set; } = string.Empty;

    [NotNull, Column("UserPassword")]
    public string Password { get; set; } = string.Empty;

    [NotNull, Column("UserRole")]
    public string Role { get; set; } = "Customer";

    public string Email { get; set; } = string.Empty;
}
