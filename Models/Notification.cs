namespace Blood_Bank.Models
{
    public class Notification
    {
        public int NotificationId { get; set; }  // PK
        public int UserId { get; set; }          // FK -> User
        public string Type { get; set; }         // RequestApproved, Reminder, etc.
        public string Message { get; set; }
        public DateTime CreatedOn { get; set; } = DateTime.Now;
        public bool IsRead { get; set; } = false;

        public User User { get; set; }
    }
}
