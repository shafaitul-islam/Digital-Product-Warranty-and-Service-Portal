// Purpose: Holds the details and update form data used by the service staff portal.

using System.ComponentModel.DataAnnotations;
using DWS.Entities.Enums;

namespace DWS.Web.UI.Models.ViewModels;

// Stores the complete details of one request assigned to a staff member.
public class ServiceStaffRequestDetailsViewModel
{
    public int ServiceRequestId { get; set; }
    public string IssueTitle { get; set; } = string.Empty;
    public string IssueDescription { get; set; } = string.Empty;
    public string CustomerNotes { get; set; } = string.Empty;
    public string AdminRemarks { get; set; } = string.Empty;
    public string StaffNotes { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string ModelNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;

    public DateTime? WarrantyStartDate { get; set; }
    public DateTime? WarrantyEndDate { get; set; }
    public bool HasActiveWarranty { get; set; }
    public bool IsPhysicalDamage { get; set; }
    public decimal ServiceCharge { get; set; }
    public decimal? FinalServiceCharge { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal RemainingAmount { get; set;}

    public List<ServiceStaffHistoryItemViewModel> History { get; set; } = new();
}

// Stores one recorded update in the service request history.
public class ServiceStaffHistoryItemViewModel
{
    public string? PreviousStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public string UpdatedByName { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

// Stores the fields a staff member can update on an assigned request.
public class UpdateServiceStaffRequestViewModel
{
    public int ServiceRequestId { get; set; }

    [Required]
    [EnumDataType(typeof(ServiceRequestStatus))]
    public ServiceRequestStatus Status { get; set; }

    [StringLength(2000, ErrorMessage = "Staff notes cannot exceed 2000 characters.")]
    [Display(Name = "Work notes")]
    public string? StaffNotes { get; set; }
}
