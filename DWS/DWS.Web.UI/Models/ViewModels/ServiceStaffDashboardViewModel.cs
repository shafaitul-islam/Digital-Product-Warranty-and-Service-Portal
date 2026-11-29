namespace DWS.Web.UI.Models.ViewModels;

public class ServiceStaffDashboardViewModel
{
    public string StaffName { get; set; } = string.Empty;
    public int TotalAssigned { get; set; }
    public int AwaitingWork { get; set; }
    public int InProgress { get; set; }
    public int Completed { get; set; }
    public List<ServiceStaffRequestItemViewModel> Requests { get; set; } = new();
}

public class ServiceStaffRequestItemViewModel
{
    public int ServiceRequestId { get; set; }
    public string IssueTitle { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string ModelNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? StaffNotes { get; set; }
}
