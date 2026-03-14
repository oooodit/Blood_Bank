namespace Blood_Bank.Models
{
    public class DonorEntity
    {
        public int DonorEntityId { get; set; }  // PK

        public int UserId { get; set; }         // FK -> User (we can wire later)
        public string Name { get; set; }
        public int Age { get; set; }
        public string Gender { get; set; }
        public string BloodGroup { get; set; }
        public string ContactNo { get; set; }
        public string City { get; set; }
        public DateTime? LastDonationDate { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
