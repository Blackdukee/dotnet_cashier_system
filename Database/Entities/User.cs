namespace DotnetCashierSystem.Database.Entities;

public class User
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public required string Role { get; set; } // Admin, Manager, Cashier
    public required string Name { get; set; }
}
