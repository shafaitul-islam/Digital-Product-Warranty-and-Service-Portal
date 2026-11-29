// Purpose: Holds data shown on the service request or staff dashboard pages.
namespace DWS.Web.UI.Models.ViewModels;

// Defines the ServiceStaffDashboardViewModel type.
public class ServiceStaffDashboardViewModel
{
    // Stores the staff name.
    public string StaffName { get; set; } = string.Empty;
    // Stores the total assigned.
    public int TotalAssigned { get; set; }
    // Stores the awaiting work.
    public int AwaitingWork { get; set; }
    // Stores the in progress.
    public int InProgress { get; set; }
    // Stores the completed.
    public int Completed { get; set; }
    // Stores the requests.
    public List<ServiceStaffRequestItemViewModel> Requests { get; set; } = new();
}

// Defines the ServiceStaffRequestItemViewModel type.
public class ServiceStaffRequestItemViewModel
{
    // Stores the service request id.
    public int ServiceRequestId { get; set; }
    // Stores the issue title.
    public string IssueTitle { get; set; } = string.Empty;
    // Stores the product name.
    public string ProductName { get; set; } = string.Empty;
    // Stores the model number.
    public string ModelNumber { get; set; } = string.Empty;
    // Stores the serial number.
    public string SerialNumber { get; set; } = string.Empty;
    // Stores the customer name.
    public string CustomerName { get; set; } = string.Empty;
    // Stores the request date.
    public DateTime RequestDate { get; set; }
    // Stores the status.
    public string Status { get; set; } = string.Empty;
    // Stores the staff notes.
    public string? StaffNotes { get; set; }
}
