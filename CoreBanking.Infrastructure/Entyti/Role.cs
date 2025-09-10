namespace CoreBanking.Infrastructure.Entity;

public class Role
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!; // Admin, Teller, Customer
    public ICollection<UserRole> UserRoles { get; set; } = [];
}

