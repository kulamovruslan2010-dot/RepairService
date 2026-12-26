using Microsoft.EntityFrameworkCore;
using RepairService.Models;

namespace RepairService.Services;

/// <summary>
/// Контекст EF Core. Строка подключения рассчитана на SQL Server LocalDB.
/// Если используется полный SQL Server (Express или другой экземпляр),
/// замените имя сервера в строке ниже.
/// </summary>
public class Db : DbContext
{
    private const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=RepairServiceDb;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True";

    /// <summary>Доступна из DbInitializer для подключения к master при создании БД.</summary>
    public const string ConnectionStringPublic = ConnectionString;

    public DbSet<User> Users => Set<User>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Master> Masters => Set<Master>();
    public DbSet<DeviceType> DeviceTypes => Set<DeviceType>();
    public DbSet<RepairRequest> RepairRequests => Set<RepairRequest>();
    public DbSet<RequestAuditLog> RequestAuditLogs => Set<RequestAuditLog>();

    // Бесключевые сущности поверх представлений — для отчётов
    public DbSet<RequestFullView> RequestFullViews => Set<RequestFullView>();
    public DbSet<OverdueView> OverdueViews => Set<OverdueView>();
    public DbSet<MasterWorkloadView> MastersWorkloadViews => Set<MasterWorkloadView>();
    public DbSet<ClientSummaryView> ClientsSummaryViews => Set<ClientSummaryView>();
    public DbSet<StatusDynamicsView> StatusDynamicsViews => Set<StatusDynamicsView>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseSqlServer(ConnectionString);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Пользователи: уникальный логин, связи 1:1 с клиентами и мастерами
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Login).IsUnique();
        modelBuilder.Entity<User>()
            .HasOne(u => u.Client).WithOne()
            .HasForeignKey<User>(u => u.ClientId);
        modelBuilder.Entity<User>()
            .HasOne(u => u.Master).WithOne()
            .HasForeignKey<User>(u => u.MasterId);

        // Заявки
        modelBuilder.Entity<RepairRequest>(entity =>
        {
            entity.Property(r => r.Status).HasMaxLength(20);
            entity.Property(r => r.Price).HasPrecision(10, 2);
            entity.HasOne(r => r.Client)
                .WithMany(c => c.Requests)
                .HasForeignKey(r => r.ClientId)
                .OnDelete(DeleteBehavior.Restrict); // клиента с заявками не удаляем
            entity.HasOne(r => r.DeviceType)
                .WithMany()
                .HasForeignKey(r => r.DeviceTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Аудит: пользователь-автор не удаляется каскадом
        modelBuilder.Entity<RequestAuditLog>(entity =>
        {
            entity.Property(a => a.OldStatus).HasMaxLength(20);
            entity.Property(a => a.NewStatus).HasMaxLength(20);
            entity.Property(a => a.OldPrice).HasPrecision(10, 2);
            entity.Property(a => a.NewPrice).HasPrecision(10, 2);
            entity.HasOne(a => a.Request)
                .WithMany()
                .HasForeignKey(a => a.RequestId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.ChangedBy)
                .WithMany()
                .HasForeignKey(a => a.ChangedByUserId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // Представления не имеют ключей
        modelBuilder.Entity<RequestFullView>().HasNoKey().ToView("v_RequestFull");
        modelBuilder.Entity<OverdueView>().HasNoKey().ToView("v_OverdueRequests");
        modelBuilder.Entity<MasterWorkloadView>().HasNoKey().ToView("v_MastersWorkload");
        modelBuilder.Entity<ClientSummaryView>().HasNoKey().ToView("v_ClientsSummary");
        modelBuilder.Entity<StatusDynamicsView>().HasNoKey().ToView("v_StatusDynamics");
    }
}
