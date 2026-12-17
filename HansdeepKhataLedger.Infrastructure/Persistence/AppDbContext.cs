using HansdeepKhataLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HansdeepKhataLedger.Infrastructure.Persistence
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

       public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Village> Villages { get; set; }    
        public DbSet<Area> Areas { get; set; }
        public DbSet<LedgerEntry> LedgerEntries { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            modelBuilder.Entity<LedgerEntry>()
                        .HasQueryFilter(l =>
                            !l.IsDeleted && !l.Customer.IsDeleted);
            modelBuilder.Entity<Customer>()
                .HasQueryFilter(c => !c.IsDeleted);
        }
    }
}
