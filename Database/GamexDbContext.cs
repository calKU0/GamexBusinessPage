using Microsoft.EntityFrameworkCore;

namespace GamexBusinessPage.Database;

public sealed class GamexDbContext : DbContext
{
    public GamexDbContext(DbContextOptions<GamexDbContext> options)
        : base(options)
    {
    }

    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();

    public DbSet<MachineEntity> Machines => Set<MachineEntity>();

    public DbSet<ServiceEntity> Services => Set<ServiceEntity>();

    public DbSet<TransportEntity> Transport => Set<TransportEntity>();

    public DbSet<ManufacturerEntity> Manufacturers => Set<ManufacturerEntity>();

    public DbSet<BookingEntity> Bookings => Set<BookingEntity>();

    public DbSet<OutboxEmailEntity> OutboxEmails => Set<OutboxEmailEntity>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        // Minutes are the finest unit used anywhere; the default datetime2(7)
        // would only add noise.
        configuration.Properties<DateTime>().HaveColumnType("datetime2(0)");
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<CategoryEntity>(entity =>
        {
            entity.ToTable("Categories");
            entity.Property(category => category.Name).HasMaxLength(200);
            entity.HasIndex(category => new { category.Kind, category.Name }).IsUnique();
        });

        model.Entity<MachineEntity>(entity =>
        {
            entity.ToTable("Machines");
            entity.Property(machine => machine.Slug).HasMaxLength(200);
            entity.Property(machine => machine.Brand).HasMaxLength(200);
            entity.Property(machine => machine.Model).HasMaxLength(200);
            entity.Property(machine => machine.Type).HasMaxLength(200);
            entity.Property(machine => machine.Weight).HasMaxLength(100);
            entity.Ignore(machine => machine.DisplayName);
            entity.HasIndex(machine => machine.Slug);
            entity.HasOne(machine => machine.Category).WithMany().HasForeignKey(machine => machine.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(machine => machine.Images).WithOne().HasForeignKey("MachineId").IsRequired();
            entity.HasMany(machine => machine.Equipment).WithOne().HasForeignKey("MachineId").IsRequired();
            entity.HasMany(machine => machine.Specifications).WithOne().HasForeignKey("MachineId").IsRequired();
        });

        model.Entity<ServiceEntity>(entity =>
        {
            entity.ToTable("Services");
            entity.Property(service => service.Name).HasMaxLength(300);
            entity.Property(service => service.PageHeading).HasMaxLength(200);
            entity.Property(service => service.MetaDescription).HasMaxLength(300);
            entity.HasOne(service => service.Category).WithMany().HasForeignKey(service => service.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(service => service.Images).WithOne().HasForeignKey("ServiceId").IsRequired();
        });

        model.Entity<TransportEntity>(entity =>
        {
            entity.ToTable("Transport");
            entity.Property(transport => transport.Vehicle).HasMaxLength(300);
            entity.Property(transport => transport.PageHeading).HasMaxLength(200);
            entity.Property(transport => transport.MetaDescription).HasMaxLength(300);
            entity.Property(transport => transport.WeightLimit).HasMaxLength(100);
            entity.HasOne(transport => transport.Category).WithMany().HasForeignKey(transport => transport.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(transport => transport.Images).WithOne().HasForeignKey("TransportId").IsRequired();
        });

        model.Entity<MachineImageEntity>().ToTable("MachineImages").Property(image => image.Path).HasMaxLength(500);
        model.Entity<ServiceImageEntity>().ToTable("ServiceImages").Property(image => image.Path).HasMaxLength(500);
        model.Entity<TransportImageEntity>().ToTable("TransportImages").Property(image => image.Path).HasMaxLength(500);
        model.Entity<EquipmentEntity>().ToTable("MachineEquipment").Property(item => item.Name).HasMaxLength(500);

        model.Entity<SpecificationEntity>(entity =>
        {
            entity.ToTable("MachineSpecifications");
            entity.Property(item => item.Name).HasMaxLength(200);
            entity.Property(item => item.Value).HasMaxLength(500);
        });

        model.Entity<ManufacturerEntity>(entity =>
        {
            entity.ToTable("Manufacturers");
            entity.Property(manufacturer => manufacturer.Name).HasMaxLength(200);
            entity.Property(manufacturer => manufacturer.Logo).HasMaxLength(500);
        });

        model.Entity<BookingEntity>(entity =>
        {
            entity.ToTable("Bookings", table => table.HasCheckConstraint("CK_Bookings_Period", "[EndsAt] > [StartsAt]"));
            entity.Property(booking => booking.Token).HasMaxLength(64).IsUnicode(false);
            entity.Property(booking => booking.FirstName).HasMaxLength(60);
            entity.Property(booking => booking.LastName).HasMaxLength(80);
            entity.Property(booking => booking.Email).HasMaxLength(200);
            entity.Property(booking => booking.Phone).HasMaxLength(30);
            entity.Property(booking => booking.SiteAddress).HasMaxLength(250);
            entity.Property(booking => booking.CustomerNote).HasMaxLength(1000);
            entity.Property(booking => booking.AdminNote).HasMaxLength(1000);
            entity.Property(booking => booking.RowVersion).IsRowVersion();
            entity.Ignore(booking => booking.Reference);
            entity.Ignore(booking => booking.CustomerName);
            entity.HasIndex(booking => booking.Token).IsUnique();
            // Every availability check asks for one machine and a stretch of time.
            entity.HasIndex(booking => new { booking.MachineId, booking.StartsAt, booking.EndsAt }).IncludeProperties(booking => booking.Status);
            entity.HasIndex(booking => new { booking.Status, booking.StartsAt });
            entity.HasOne(booking => booking.Machine).WithMany().HasForeignKey(booking => booking.MachineId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<OutboxEmailEntity>(entity =>
        {
            entity.ToTable("OutboxEmails");
            entity.Property(email => email.ToAddress).HasMaxLength(200);
            entity.Property(email => email.ToName).HasMaxLength(200);
            entity.Property(email => email.ReplyTo).HasMaxLength(200);
            entity.Property(email => email.Subject).HasMaxLength(300);
            entity.Property(email => email.LastError).HasMaxLength(500);
            entity.HasIndex(email => email.NextAttemptAt).HasFilter("[SentAt] IS NULL");
            entity.HasOne(email => email.Booking).WithMany().HasForeignKey(email => email.BookingId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
