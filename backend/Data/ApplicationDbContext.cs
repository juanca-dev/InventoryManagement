using InventoryDB.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InventoryDB.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Product> Products => Set<Product>();
        public DbSet<Movement> Movements => Set<Movement>();
        public DbSet<MovementDetail> MovementDetails => Set<MovementDetail>();
        public DbSet<SalePayment> SalePayments => Set<SalePayment>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<CustomerTransaction> CustomerTransactions => Set<CustomerTransaction>();
        public DbSet<CustomOrder> CustomOrders => Set<CustomOrder>();
        public DbSet<GalleryItem> GalleryItems => Set<GalleryItem>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Product>(entity =>
            {
                entity.HasIndex(p => p.Code).IsUnique();
                entity.Property(p => p.Status).HasConversion<string>();
            });

            builder.Entity<Movement>(entity =>
            {
                entity.Property(m => m.MovementType).HasConversion<string>();
                entity.HasMany(m => m.Details)
                      .WithOne(d => d.Movement!)
                      .HasForeignKey(d => d.MovementId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<MovementDetail>(entity =>
            {
                entity.HasOne(d => d.Product)
                      .WithMany(p => p.MovementDetails)
                      .HasForeignKey(d => d.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<SalePayment>(entity =>
            {
                entity.HasOne(sp => sp.Movement)
                      .WithMany()
                      .HasForeignKey(sp => sp.MovementId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<CustomerTransaction>(entity =>
            {
                entity.Property(ct => ct.Type).HasConversion<string>();

                entity.HasOne(ct => ct.Customer)
                      .WithMany(c => c.Transactions)
                      .HasForeignKey(ct => ct.CustomerId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ct => ct.Movement)
                      .WithMany()
                      .HasForeignKey(ct => ct.MovementId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<CustomOrder>(entity =>
            {
                entity.Property(o => o.Status).HasConversion<string>();
            });
        }
    }
}
