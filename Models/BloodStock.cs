namespace Blood_Bank.Models
{
    public class BloodStock
    {
        public int BloodStockId { get; set; }    // PK
        public string BloodGroup { get; set; }
        public int UnitsAvailable { get; set; }
        public int MinimumThreshold { get; set; }
        public DateTime LastUpdatedDate { get; set; } = DateTime.Now;
    }
}
