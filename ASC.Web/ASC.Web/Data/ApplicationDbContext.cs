using ASC.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
namespace ASC.Web.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<ServiceRequest> ServiceRequests { get; set; }

        public DbSet<MasterDataKey> MasterDataKeys { get; set; }

        public DbSet<MasterDataValue> MasterDataValues { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ServiceNotification> ServiceNotifications { get; set; }

        public DbSet<Promotion> Promotions { get; set; }

        public DbSet<ChatMessage> ChatMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ChatMessage>(entity =>
            {
                entity.Property(x => x.ServiceRequestId)
                    .HasMaxLength(450)
                    .IsRequired();

                entity.Property(x => x.SenderUserId)
                    .HasMaxLength(450)
                    .IsRequired();

                entity.Property(x => x.SenderEmail)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.SenderDisplayName)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(x => x.Message)
                    .HasMaxLength(2000)
                    .IsRequired();

                entity.HasIndex(x => new { x.ServiceRequestId, x.SentAtUtc });

                entity.HasOne(x => x.ServiceRequest)
                    .WithMany()
                    .HasForeignKey(x => x.ServiceRequestId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Product>()
                .Property(x => x.Price)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Promotion>(entity =>
            {
                entity.Property(x => x.Title)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.PromotionCode)
                    .HasMaxLength(50);

                entity.Property(x => x.DiscountType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.DiscountValue)
                    .HasColumnType("decimal(18,2)");
            });
        }
    }
}
