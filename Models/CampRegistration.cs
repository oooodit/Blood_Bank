namespace Blood_Bank.Models
{
    public class CampRegistration
    {
        public int CampRegistrationId { get; set; }  // PK
        public int CampId { get; set; }              // FK -> Camp
        public int UserId { get; set; }              // FK -> User
        public DateTime RegisteredOn { get; set; } = DateTime.Now;

        public Camp? Camp { get; set; }
        public User? User { get; set; }
    }
}
