using App_ZeroLogin.Models;
using Microsoft.EntityFrameworkCore;

namespace App_ZeroLogin.Data
{
    public class AppDbContext :DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<RegisteredApplication> RegisteredApplications => Set<RegisteredApplication>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<RegisteredApplication>()
                .HasIndex(a => a.ClientId)
                .IsUnique();
        }
    }
}
