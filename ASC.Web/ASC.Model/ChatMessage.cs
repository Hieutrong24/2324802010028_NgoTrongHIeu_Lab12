using System.ComponentModel.DataAnnotations;

namespace ASC.Model
{
    public class ChatMessage : BaseEntity
    {
        [Required]
        public string ServiceRequestId { get; set; } = string.Empty;

        [Required]
        public string SenderUserId { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string SenderEmail { get; set; } = string.Empty;

        [Required]
        public string SenderDisplayName { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;

        public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;

        public ServiceRequest? ServiceRequest { get; set; }
    }
}
