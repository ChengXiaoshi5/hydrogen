using HydrogenAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace HydrogenAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<HydrogenSource> Sources { get; set; }
        public DbSet<HydrogenConsumer> Consumers { get; set; }
        public DbSet<HydrogenSupply> Supplies { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<HydrogenSupply>()
                .HasOne<HydrogenSource>()
                .WithMany()
                .HasForeignKey(supply => supply.SourceId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<HydrogenSupply>()
                .HasOne<HydrogenConsumer>()
                .WithMany()
                .HasForeignKey(supply => supply.ConsumerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Одна запись хранит весь расход между этой парой установок.
            modelBuilder.Entity<HydrogenSupply>()
                .HasIndex(supply => new { supply.SourceId, supply.ConsumerId })
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(user => user.Login)
                .IsUnique();
        }
    }
}
