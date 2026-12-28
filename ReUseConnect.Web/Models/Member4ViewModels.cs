using ReUseConnect.Web.Models.Enums;

namespace ReUseConnect.Web.Models;

public class MessageThreadSummaryViewModel
{
    public InterestRequest Request { get; set; } = null!;
    public int UnreadCount { get; set; }
    public string OtherPartyName { get; set; } = string.Empty;
}

public class MessageThreadViewModel
{
    public InterestRequest Request { get; set; } = null!;
    public List<Message> Messages { get; set; } = new();
    public ApplicationUser OtherParty { get; set; } = null!;
    public bool IApprovedContact { get; set; }
    public bool OtherApprovedContact { get; set; }
    public bool BothApprovedContact { get; set; }
}

public class AdminDashboardViewModel
{
    public int PendingOrganizations { get; set; }
    public int OpenReports { get; set; }
    public int TotalProducts { get; set; }
    public int TotalUsers { get; set; }
}

public class AdminReportRowViewModel
{
    public Report Report { get; set; } = null!;
    public string ReporterName { get; set; } = string.Empty;
    public string TargetLabel { get; set; } = string.Empty;
}

public class AdminUserRowViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public IList<string> Roles { get; set; } = new List<string>();
}

public class AdminReportDetailsViewModel
{
    public int ReportId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; }

    public string ReporterName { get; set; } = string.Empty;
    public string ReporterEmail { get; set; } = string.Empty;

    public int? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string? ProductType { get; set; }
    public string? CategoryName { get; set; }
    public string? ProductDescription { get; set; }
    public ListingType? ListingType { get; set; }
    public decimal? Price { get; set; }
    public int? Quantity { get; set; }
    public string? Condition { get; set; }
    public string? Location { get; set; }
    public string? ImagePath { get; set; }
    public ProductStatus? ProductStatus { get; set; }

    public string? ReportedUserId { get; set; }
    public string? ReportedUserName { get; set; }
    public string? ReportedUserEmail { get; set; }
    public bool? ReportedUserIsActive { get; set; }
}