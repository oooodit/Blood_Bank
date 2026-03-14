using Blood_Bank.Models;
using Microsoft.EntityFrameworkCore;

namespace Blood_Bank.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // We’ll fill these properly soon
        public DbSet<User> Users { get; set; }
        public DbSet<DonorEntity> Donors { get; set; }
        public DbSet<BloodRequest> BloodRequests { get; set; }
        public DbSet<BloodStock> BloodStock { get; set; }
        public DbSet<Donation> Donations { get; set; }
        public DbSet<Camp> Camps { get; set; }
        public DbSet<CampRegistration> CampRegistrations { get; set; }
        public DbSet<Notification> Notifications { get; set; }
    }
}
