namespace Pinger.Application.Domain;

public class User: BaseEntity
{
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }

    public string ? FullName { get; set; }
    
    public ICollection<UserRole>  UserRoles { get; set; } =  new List<UserRole>();
    public ICollection<UserSession>  UserSessions { get; set; } =  new List<UserSession>();
}