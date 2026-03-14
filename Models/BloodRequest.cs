namespace Blood_Bank.Models
{
    public class BloodRequest
    {
        public int BloodRequestId { get; set; }      // PK
        public int CreatedByUserId { get; set; }     // FK -> User
        public string PatientName { get; set; }
        public string RequestType { get; set; }      // Personal / Hospital
        public string HospitalName { get; set; }
        public string BloodGroup { get; set; }
        public int UnitsRequired { get; set; }
        public DateTime RequestDate { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Pending";

        public int? ProcessedByUserId { get; set; }  // Admin, optional
        public DateTime? ProcessedDate { get; set; }

        // Keep ONLY these two nav properties,
        // and make sure User does NOT have collections back to BloodRequest
        public User CreatedByUser { get; set; }
        public User ProcessedByUser { get; set; }
    }
}
