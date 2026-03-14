namespace Blood_Bank.Models
{
    public class Camp
    {
        public int CampId { get; set; }          // PK
        public string Name { get; set; }
        public string Location { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Organizer { get; set; }

        public ICollection<CampRegistration> Registrations { get; set; }
    }
}
