// Purpose: Holds data used by the admin page and its controller.
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DWS.Web.UI.Models.ViewModels;

// Defines the AdminUsersViewModel data model.
public class AdminUsersViewModel
{
    // Stores the search term.
    public string? SearchTerm { get; set; }
    // Stores the users.
    public List<AdminUserItemViewModel> Users { get; set; } = new();
}

// Defines the AdminUserItemViewModel data model.
public class AdminUserItemViewModel
{
    // Stores the user id.
    public int UserId { get; set; }
    // Stores the full name.
    public string FullName { get; set; } = string.Empty;
    // Stores the email.
    public string Email { get; set; } = string.Empty;
    // Stores the phone number.
    public string PhoneNumber { get; set; } = string.Empty;
    // Stores the roles.
    public string Roles { get; set; } = string.Empty;
    // Stores the is active.
    public bool IsActive { get; set; }
    // Stores the created at.
    public DateTime CreatedAt { get; set; }
}

// Defines the AdminRegistrationsViewModel data model.
public class AdminRegistrationsViewModel
{
    // Stores the registrations.
    public List<AdminRegistrationItemViewModel> Registrations { get; set; } = new();
}

// Defines the AdminRegistrationItemViewModel data model.
public class AdminRegistrationItemViewModel
{
    // Stores the product registration id.
    public int ProductRegistrationId { get; set; }
    // Stores the customer name.
    public string CustomerName { get; set; } = string.Empty;
    // Stores the customer email.
    public string CustomerEmail { get; set; } = string.Empty;
    // Stores the product name.
    public string ProductName { get; set; } = string.Empty;
    // Stores the model number.
    public string ModelNumber { get; set; } = string.Empty;
    // Stores the serial number.
    public string SerialNumber { get; set; } = string.Empty;
    // Stores the purchase date.
    public DateTime PurchaseDate { get; set; }
    // Stores the registration date.
    public DateTime RegistrationDate { get; set; }
    // Stores the status.
    public string Status { get; set; } = string.Empty;
    // Stores the admin remarks.
    public string? AdminRemarks { get; set; }
    // Stores the has warranty.
    public bool HasWarranty { get; set; }
}

// Defines the AdminWarrantiesViewModel data model.
public class AdminWarrantiesViewModel
{
    // Stores the warranties.
    public List<AdminWarrantyItemViewModel> Warranties { get; set; } = new();
}

// Defines the AdminWarrantyItemViewModel data model.
public class AdminWarrantyItemViewModel
{
    // Stores the warranty id.
    public int WarrantyId { get; set; }
    // Stores the customer name.
    public string CustomerName { get; set; } = string.Empty;
    // Stores the customer email.
    public string CustomerEmail { get; set; } = string.Empty;
    // Stores the product name.
    public string ProductName { get; set; } = string.Empty;
    // Stores the serial number.
    public string SerialNumber { get; set; } = string.Empty;
    // Stores the start date.
    public DateTime StartDate { get; set; }
    // Stores the end date.
    public DateTime EndDate { get; set; }
    // Stores the duration in months.
    public int DurationInMonths { get; set; }
    // Stores the qr code token.
    public string QrCodeToken { get; set; } = string.Empty;
    // Stores whether the warranty is activated.
    public bool IsActive { get; set; }
    // Stores the public URL opened by the QR code.
    public string VerificationUrl { get; set; } = string.Empty;
    // Stores the QR code as a base64 SVG image.
    public string QrCodeDataUri { get; set; } = string.Empty;
}

// Defines the WarrantyFormViewModel data model.
public class WarrantyFormViewModel
{
    // Stores the warranty id.
    public int WarrantyId { get; set; }

    [Required(ErrorMessage = "Select an approved product registration.")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a valid registration.")]
    // Stores the product registration id.
    public int ProductRegistrationId { get; set; }

    // Stores the registrations.
    public List<SelectListItem> Registrations { get; set; } = new();

    [Required]
    [DataType(DataType.Date)]
    [Range(typeof(DateTime), "2000-01-01", "2100-12-31",
        ErrorMessage = "Enter a valid warranty start date.")]
    // Stores the start date.
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required]
    [Range(1, 120, ErrorMessage = "Duration must be between 1 and 120 months.")]
    // Stores the duration in months.
    public int DurationInMonths { get; set; } = 12;

    // Stores the is active.
    public bool IsActive { get; set; } = true;
}

// Defines the UpdateServiceRequestViewModel data model.
public class UpdateServiceRequestViewModel
{
    // Stores the service request id.
    public int ServiceRequestId { get; set; }

    // Admin confirms whether the reported issue is physical damage.
    [Display(Name = "Physical damage confirmed")]
    public bool IsPhysicalDamage { get; set; }

    [Required]
    // Stores the status.
    public DWS.Entities.Enums.ServiceRequestStatus Status { get; set; }

    // Stores the assigned staff id.
    public int? AssignedStaffId { get; set; }

    // Shows the current staff member when assignment is locked.
    public string AssignedStaffName { get; set; } = "Not Assigned";

    // Stores the staff members.
    public List<SelectListItem> StaffMembers { get; set; } = new();

    [StringLength(1000)]
    // Stores the admin remarks.
    public string? AdminRemarks { get; set; }

}

// Defines the EditProductViewModel data model.
public class EditProductViewModel
{
    // Stores the product id.
    public int ProductId { get; set; }

    [Required, StringLength(150)]
    // Stores the name.
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(100)]
    // Stores the model number.
    public string ModelNumber { get; set; } = string.Empty;

    [StringLength(1000)]
    // Stores the description.
    public string? Description { get; set; }

    [Range(1, int.MaxValue)]
    // Stores the brand id.
    public int BrandId { get; set; }

    [Range(1, int.MaxValue)]
    // Stores the category id.
    public int CategoryId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999")]
    // Stores the price.
    public decimal Price { get; set; }

    // Stores the is active.
    public bool IsActive { get; set; } = true;
    // Stores the brands.
    public List<SelectListItem> Brands { get; set; } = new();
    // Stores the categories.
    public List<SelectListItem> Categories { get; set; } = new();
}

// Defines the CategoryFormViewModel data model.
public class CategoryFormViewModel
{
    // Stores the category id.
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100)]
    // Stores the name.
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    // Stores the description.
    public string? Description { get; set; }

    // Stores the is active.
    public bool IsActive { get; set; } = true;
}

// Defines the AdminReportsViewModel data model.
public class AdminReportsViewModel
{
    // Stores the total users.
    public int TotalUsers { get; set; }
    // Stores the active users.
    public int ActiveUsers { get; set; }
    // Stores the total products.
    public int TotalProducts { get; set; }
    // Stores the active products.
    public int ActiveProducts { get; set; }
    // Stores the total registrations.
    public int TotalRegistrations { get; set; }
    // Stores the pending registrations.
    public int PendingRegistrations { get; set; }
    // Stores the approved registrations.
    public int ApprovedRegistrations { get; set; }
    // Stores the rejected registrations.
    public int RejectedRegistrations { get; set; }
    // Stores the total warranties.
    public int TotalWarranties { get; set; }
    // Stores the active warranties.
    public int ActiveWarranties { get; set; }
    // Stores the expired warranties.
    public int ExpiredWarranties { get; set; }
    // Stores the total service requests.
    public int TotalServiceRequests { get; set; }
    // Stores the pending service requests.
    public int PendingServiceRequests { get; set; }
    // Stores the completed service requests.
    public int CompletedServiceRequests { get; set; }
}

// Defines the CreateStaffViewModel data model.
public class CreateStaffViewModel
{
    [Required, StringLength(120)]
    // Stores the full name.
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    // Stores the email.
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    // Stores the phone number.
    public string? PhoneNumber { get; set; }

    [Required, MinLength(8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Password must include an uppercase letter, a lowercase letter and a number.")]
    [DataType(DataType.Password)]
    // Stores the password.
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password))]
    // Stores the confirm password.
    public string ConfirmPassword { get; set; } = string.Empty;
}


// Defines the AdminProfileEditViewModel data model.
public class AdminProfileEditViewModel
{
    [Required, StringLength(120)]
    // Stores the full name.
    public string FullName { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    // Stores the phone number.
    public string? PhoneNumber { get; set; }
}

// Defines the AdminChangePasswordViewModel data model.
public class AdminChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    // Stores the current password.
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Password must include an uppercase letter, a lowercase letter and a number.")]
    [DataType(DataType.Password)]
    // Stores the new password.
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(NewPassword))]
    // Stores the confirm password.
    public string ConfirmPassword { get; set; } = string.Empty;
}
