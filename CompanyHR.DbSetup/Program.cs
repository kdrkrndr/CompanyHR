// Adapted from CompanyHR lab A1. Use a fresh local lab database.
using Microsoft.EntityFrameworkCore;

var connectionString = Environment.GetEnvironmentVariable("COMPANYDB_CONNECTION")
    ?? throw new InvalidOperationException("Set COMPANYDB_CONNECTION first.");
await using var db = new LegacyHrContext(connectionString);
if (!await db.Database.EnsureCreatedAsync())
{
    Console.WriteLine("Database already contains tables. Setup stopped without changing data.");
    return;
}

Department[] departments =
[
    new() { ShortName = "HR", LongName = "Human Resources" },
    new() { ShortName = "FN", LongName = "Finance" },
    new() { ShortName = "TE", LongName = "Technology" },
    new() { ShortName = "MK", LongName = "Marketing" }
];

foreach (var d in departments) { db.Departments.Add(d); await db.SaveChangesAsync(); }

var (hr, fn, te) = (departments[0], departments[1], departments[2]);
Employee[] employees =
[
    NewEmployee("Bob",         "Jones",   60000m, true,   new(2019, 3, 1),   hr),
    NewEmployee("Sarah",       "Jameson", 80000m, true,   new(2018, 7, 15), fn),
    NewEmployee("Douglas", "Roberts", 40000m, false, new(2022, 1, 10), hr),
    NewEmployee("Jane",        "Stevens", 30000m, false, new(2024, 9, 2),    te),
    NewEmployee("Liam",        "Ng",      72000m, false, new(2021, 5, 20), te),
    NewEmployee("Priya",       "Patel",   95000m, true,   new(2017, 11, 1), te)
];
foreach (var e in employees) { db.Employees.Add(e); await db.SaveChangesAsync(); }

Console.WriteLine($"CompanyDb ready: {await db.Departments.CountAsync()} departments, " +
    $"{await db.Employees.CountAsync()} employees.");

static Employee NewEmployee(string first, string last, decimal salary, bool isManager,
    DateOnly hired, Department department) => new()
{
    FirstName = first, LastName = last,
    Email = $"{first}.{last}@companyhr.dev".ToLowerInvariant(),
    AnnualSalary = salary, IsManager = isManager, HireDate = hired, Department = department
};


public class Department
{
    public int Id { get; set; }
    public string ShortName { get; set; } = "";
    public string LongName { get; set; } = "";
    public List<Employee> Employees { get; set; } = [];
}

public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public decimal AnnualSalary { get; set; }
    public bool IsManager { get; set; }
    public DateOnly HireDate { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
}

public class LegacyHrContext(string connectionString) : DbContext
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
    
    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
    options.UseSqlServer(connectionString);
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Department>(d =>
        {
            d.Property(x => x.ShortName).HasMaxLength(10);
            d.Property(x => x.LongName).HasMaxLength(100);
            d.HasIndex(x => x.ShortName).IsUnique();
        });
        modelBuilder.Entity<Employee>(e =>
        {
            e.Property(x => x.FirstName).HasMaxLength(50);
            e.Property(x => x.LastName).HasMaxLength(50);
            e.Property(x => x.Email).HasMaxLength(150);
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.AnnualSalary).HasPrecision(18, 2);
            e.HasOne(x => x.Department).WithMany(d => d.Employees)
                .HasForeignKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
