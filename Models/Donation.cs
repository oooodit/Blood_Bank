namespace Blood_Bank.Models
{
    public class Donation
    {
        public int DonationId { get; set; }          // PK
        public int DonorId { get; set; }             // FK -> Donor
        public int? BloodRequestId { get; set; }     // FK -> BloodRequest (when issued)
        public string BloodGroup { get; set; }
        public int UnitsDonated { get; set; }
        public DateTime DonationDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        public string Status { get; set; }           // Collected / Issued / Discarded

        public Donor Donor { get; set; }
        public BloodRequest BloodRequest { get; set; }
    }
}
