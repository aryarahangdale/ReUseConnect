using System.ComponentModel.DataAnnotations;

namespace ReUseConnect.Web.Models;

public class Report
{
    public int Id { get; set; }
    public string ReporterId { get; set; } = "";
    public int? ProductId { get; set; }
    public string? ReportedUserId { get; set; }
    [Required, StringLength(1000)] public string Reason { get; set; } = "";
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}