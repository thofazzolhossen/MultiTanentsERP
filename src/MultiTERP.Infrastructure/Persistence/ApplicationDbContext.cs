using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Administration.Entities;
using MultiTERP.Domain.CRM.Entities;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly ITenantContext _tenantContext;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    /// <summary>Used by global query filters. EF parameterises this per query.</summary>
    public Guid? CurrentTenantId => _tenantContext.TenantId;

    /// <summary>Used by global query filters. Host users bypass tenant isolation.</summary>
    public bool IsHostContext => _tenantContext.IsHost;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<AppRole> Roles => Set<AppRole>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<TenantModule> TenantModules => Set<TenantModule>();
    public DbSet<TenantPage> TenantPages => Set<TenantPage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<CustomerType> CustomerTypes => Set<CustomerType>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Host-only aggregate.
        modelBuilder.Entity<Tenant>().HasQueryFilter(t => !t.IsDeleted);

        // Identity (TenantId is nullable because host users/roles are not tenant scoped).
        modelBuilder.Entity<AppUser>()
            .HasQueryFilter(u => (IsHostContext || u.TenantId == CurrentTenantId) && !u.IsDeleted);
        modelBuilder.Entity<AppRole>()
            .HasQueryFilter(r => (IsHostContext || r.TenantId == CurrentTenantId) && !r.IsDeleted);
        modelBuilder.Entity<UserRole>()
            .HasQueryFilter(ur => IsHostContext || ur.TenantId == CurrentTenantId);

        // Permission + module grants.
        modelBuilder.Entity<TenantModule>()
            .HasQueryFilter(m => IsHostContext || m.TenantId == CurrentTenantId);
        modelBuilder.Entity<TenantPage>()
            .HasQueryFilter(p => IsHostContext || p.TenantId == CurrentTenantId);
        modelBuilder.Entity<RolePermission>()
            .HasQueryFilter(p => IsHostContext || p.TenantId == CurrentTenantId);
        modelBuilder.Entity<UserPermission>()
            .HasQueryFilter(p => IsHostContext || p.TenantId == CurrentTenantId);

        // CRM isolation.
        modelBuilder.Entity<CustomerType>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Customer>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Contact>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Lead>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Opportunity>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);

        // HRM isolation.
        modelBuilder.Entity<Department>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
        modelBuilder.Entity<Employee>()
            .HasQueryFilter(e => (IsHostContext || e.TenantId == CurrentTenantId) && !e.IsDeleted);
    }
}
