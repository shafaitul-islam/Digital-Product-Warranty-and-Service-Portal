// Purpose: Holds the data used by the customer dashboard and portal pages.

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DWS.Web.UI.Models.ViewModels;

// Stores totals and recent items shown on the customer dashboard.
public class CustomerDashboardViewModel
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public int TotalProducts { get; set; }
    public int PendingRegistrations { get; set; }
    public int ApprovedProducts { get; set; }
    public int ActiveWarranties { get; set; }
    public int ExpiringWarranties { get; set; }
    public int OpenServiceRequests { get; set; }
    public int UnreadNotifications { get; set; }
    public List<CustomerProductItemViewModel> RecentProducts { get; set; } = new();
    public List<CustomerServiceRequestItemViewModel> RecentServiceRequests { get; set; } = new();
    public List<CustomerNotificationItemViewModel> RecentNotifications { get; set; } = new();
}

// Stores one registered product shown in the customer portal.
public class CustomerProductItemViewModel
{
    public int ProductRegistrationId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string ModelNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; }
    public DateTime RegistrationDate { get; set; }
    public string RegistrationStatus { get; set; } = string.Empty;
    public DateTime? WarrantyEndDate { get; set; }
    public bool HasActiveWarranty { get; set; }
}

// Stores the customer product list and its summary.
public class CustomerProductsViewModel
{
    public string CustomerName { get; set; } = string.Empty;
    public int TotalProducts { get; set; }
    public int PendingApprovals { get; set; }
    public int ActiveWarranties { get; set; }
    public List<CustomerProductItemViewModel> Products { get; set; } = new();
}

// Stores warranty information for one registered product.
public class CustomerWarrantyItemViewModel
{
    public int WarrantyId { get; set; }
    public int ProductRegistrationId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DurationInMonths { get; set; }
    public bool IsCurrentlyValid { get; set; }
}

// Stores customer warranty records.
public class CustomerWarrantiesViewModel
{
    public List<CustomerWarrantyItemViewModel> Warranties { get; set; } = new();
}

// Stores one service request shown to the customer.
public class CustomerServiceRequestItemViewModel
{
    public int ServiceRequestId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string IssueTitle { get; set; } = string.Empty;
    public DateTime RequestDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? StaffNotes { get; set; }
    public string? AdminRemarks { get; set; }
    public decimal ServiceCharge { get; set; }
    public decimal? FinalServiceCharge { get; set; }
    public decimal ChargeToPay { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal RemainingAmount { get; set; }
    public bool IsChargeFinal { get; set; }
    public bool HasSuccessfulPayment { get; set; }
    public bool HasPendingPayment { get; set; }
    public bool HasPendingCashPayment { get; set; }
    public bool HasRiskReviewPayment { get; set; }
    public bool IsPhysicalDamage { get; set; }
    public bool RequiresPaidService { get; set; }
    public string? PendingPaymentUrl { get; set; }
}

// Stores all service requests for the current customer.
public class CustomerServiceRequestsViewModel
{
    public List<CustomerServiceRequestItemViewModel> Requests { get; set; } = new();
}

// Stores one notification shown to the customer.
public class CustomerNotificationItemViewModel
{
    public int NotificationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Stores notifications for the current customer.
public class CustomerNotificationsViewModel
{
    public int UnreadCount { get; set; }
    public List<CustomerNotificationItemViewModel> Notifications { get; set; } = new();
}

// Stores the fields needed to register a product.
public class RegisterProductViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a product.")]
    [Display(Name = "Product")]
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Enter the product serial number.")]
    [StringLength(100)]
    [Display(Name = "Serial number")]
    public string SerialNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the purchase date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Purchase date")]
    public DateTime PurchaseDate { get; set; } = DateTime.Today;

    public List<SelectListItem> AvailableProducts { get; set; } = new();
}

// Stores the fields needed to submit a product service request.
public class CreateCustomerServiceRequestViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Select one of your approved products.")]
    [Display(Name = "Registered product")]
    public int ProductRegistrationId { get; set; }

    [Required(ErrorMessage = "Enter a short issue title.")]
    [StringLength(150)]
    [Display(Name = "Issue title")]
    public string IssueTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe the product issue.")]
    [StringLength(2000)]
    [Display(Name = "Issue description")]
    public string IssueDescription { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Additional notes")]
    public string? CustomerNotes { get; set; }

    [Display(Name = "This issue is caused by physical damage")]
    public bool IsPhysicalDamage { get; set; }

    public List<SelectListItem> AvailableProducts { get; set; } = new();
}
