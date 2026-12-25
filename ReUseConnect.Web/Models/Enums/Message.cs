using System.ComponentModel.DataAnnotations;

namespace ReUseConnect.Web.Models;

public class Message
{
    public int Id { get; set; }
    public int InterestRequestId { get; set; }
    public InterestRequest? InterestRequest { get; set; }
    public string SenderId { get; set; } = "";
    public ApplicationUser? Sender { get; set; }
    [Required, StringLength(2000)] public string MessageText { get; set; } = "";
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }
}