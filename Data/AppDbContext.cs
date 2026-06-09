using Microsoft.EntityFrameworkCore;
using Wallet.API.Models;

namespace Wallet.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Wallets> Wallets => Set<Wallets>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
    }
}
