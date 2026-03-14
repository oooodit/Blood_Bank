using System;

namespace Blood_Bank.Models
{
    public class CampRegistrantViewModel
    {
        public int CampRegistrationId { get; set; }
        public int UserId { get; set; }
        public string DonorName { get; set; }
        public string BloodGroup { get; set; }
        public string ContactNo { get; set; }
        public string City { get; set; }
        public DateTime RegisteredOn { get; set; }
    }
}
