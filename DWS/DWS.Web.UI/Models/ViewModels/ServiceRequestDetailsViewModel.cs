// Purpose: Holds data shown on the service request or staff dashboard pages.
using System;

namespace DWS.Web.UI.Models.ViewModels
{
    // ViewModel for displaying complete service request details.
    public class ServiceRequestDetailsViewModel
    {
        // Unique service request ID.
        public int ServiceRequestId { get; set; }

        // Customer information.
        public string CustomerName { get; set; } = string.Empty;
        // Stores the customer email.
        public string CustomerEmail { get; set; } = string.Empty;

        // Product information.
        public string ProductName { get; set; } = string.Empty;
        // Stores the serial number.
        public string SerialNumber { get; set; } = string.Empty;
        // Stores the purchase date.
        public DateTime PurchaseDate { get; set; }

        // Service request information.
        public string IssueTitle { get; set; } = string.Empty;
        // Stores the issue description.
        public string IssueDescription { get; set; } = string.Empty;
        // Stores the customer notes.
        public string CustomerNotes { get; set; } = string.Empty;
        // Stores the request date.
        public DateTime RequestDate { get; set; }
        // Stores the status.
        public string Status { get; set; } = string.Empty;

        // Admin-defined charge for this service request.
        public decimal ServiceCharge { get; set; }
        public decimal? FinalServiceCharge { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal RemainingCharge { get; set; }

        // Shows whether the issue was confirmed as physical damage.
        public bool IsPhysicalDamage { get; set; }

        // Shows whether a cash payment is waiting for admin confirmation.
        public bool CashPaymentPending { get; set; }
        // Shows whether a gateway payment requires manual risk review.
        public bool RiskPaymentPending { get; set; }
        public string? PaymentGatewayStatus { get; set; }
        public string? PaymentBankTransactionId { get; set; }

        // Most recent payment attempt details for this service request.
        public string PaymentStatus { get; set; } = "Not required";
        public int? PaymentId { get; set; }
        public DateTime? PaidAt { get; set; }
        public string? PaymentTransactionId { get; set; }

        // Staff assignment information.
        public string AssignedStaffName { get; set; } = "Not Assigned";

        // Warranty information.
        public DateTime? WarrantyStartDate { get; set; }
        // Stores the warranty end date.
        public DateTime? WarrantyEndDate { get; set; }
        // Stores the is warranty active.
        public bool IsWarrantyActive { get; set; }

        // Admin and staff remarks.
        public string AdminRemarks { get; set; } = string.Empty;
        // Stores the staff notes.
        public string StaffNotes { get; set; } = string.Empty;
    }
}