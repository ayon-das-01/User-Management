namespace UserManagement.Models;

public enum UserStatus
{
    Unverified = 0,
    Active = 1,
    Blocked = 2
}

public class User
{
    public Guid Id {get; set;} = Guid.NewGuid();
    public string Name {get; set;} = string.Empty;
    public string Email {get; set;} = string.Empty;
    public string PasswordHash {get; set;} = string.Empty;
    public UserStatus Status {get; set;} = UserStatus.Unverified;
    public DateTime RegisteredAt {get; set;} = DateTime.UtcNow;
    public DateTime? LastLoginAt {get; set;}
    public string? VerificationToken {get; set;}
}