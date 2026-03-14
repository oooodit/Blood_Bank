using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace Blood_Bank.Models
{
    public class BloodBankContext : DbContext
    {
        public BloodBankContext(DbContextOptions<BloodBankContext> options)
            : base(options)
        {
        }

        public DbSet<Donor> Donors { get; set; }
    }

    public class Donor
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string BloodGroup { get; set; }
        public string Phone { get; set; }
        public string City { get; set; }
    }
}
