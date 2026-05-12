using MarufMallForShop.Models.Enums;

namespace MarufMallForShop.Models
{
    public class OtpModels
    {
        public int Id { get; set; }
        public string PhoneNumber { get; set; }
        public int Code { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public OtpStatus Status { get; set; }
        public int AttemptCount { get; set; }
        public int ResendCount  { get; set; }
    }
}
