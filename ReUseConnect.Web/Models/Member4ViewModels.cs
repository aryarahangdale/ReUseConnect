namespace ReUseConnect.Web.Models;

public class MessageThreadSummaryViewModel
{
    public InterestRequest Request { get; set; } = null!;
    public int UnreadCount { get; set; }
    public string OtherPartyName { get; set; } = "Participant";
}

public class MessageThreadViewModel
{
    public InterestRequest Request { get; set; } = null!;
    public List<Message> Messages { get; set; } = new();
    public ApplicationUser? OtherParty { get; set; }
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
    public string ReporterName { get; set; } = "Unknown";
    public string TargetLabel { get; set; } = "N/A";
}

public class AdminUserRowViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public IList<string> Roles { get; set; } = new List<string>();
}