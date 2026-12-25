using System.ComponentModel.DataAnnotations;

namespace ReUseConnect.Web.Models;

public class Notification
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    [Required, StringLength(300)] public string Text { get; set; } = "";
    public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}