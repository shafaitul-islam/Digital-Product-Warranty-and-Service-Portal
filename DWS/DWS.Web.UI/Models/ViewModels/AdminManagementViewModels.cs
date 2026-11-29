using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DWS.Web.UI.Models.ViewModels;

public class AdminUsersViewModel
{
    public string? SearchTerm { get; set; }
    public List<AdminUserItemViewModel> Users { get; set; } = new();
}

public class AdminUserItemViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Roles { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AdminRegistrationsViewModel
{
    public List<AdminRegistrationItemViewModel> Registrations { get; set; } = new();
}

public class AdminRegistrationItemViewModel
{
    public int ProductRegistrationId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string ModelNumber { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateTime PurchaseDate { get; set; }
    public DateTime RegistrationDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? InvoiceImagePath { get; set; }
    public string? AdminRemarks { get; set; }
    public bool HasWarranty { get; set; }
}

public class AdminWarrantiesViewModel
{
    public List<AdminWarrantyItemViewModel> Warranties { get; set; } = new();
}

public class AdminWarrantyItemViewModel
{
    public int WarrantyId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DurationInMonths { get; set; }
    public string QrCodeToken { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class WarrantyFormViewModel
{
    public int WarrantyId { get; set; }

    [Required(ErrorMessage = "Select an approved product registration.")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a valid registration.")]
    public int ProductRegistrationId { get; set; }

    public List<SelectListItem> Registrations { get; set; } = new();

    [Required]
    [DataType(DataType.Date)]
    [Range(typeof(DateTime), "2000-01-01", "2100-12-31",
        ErrorMessage = "Enter a valid warranty start date.")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required]
    [Range(1, 120, ErrorMessage = "Duration must be between 1 and 120 months.")]
    public int DurationInMonths { get; set; } = 12;

    public bool IsActive { get; set; } = true;
}

public class UpdateServiceRequestViewModel
{
    public int ServiceRequestId { get; set; }

    [Required]
    public DWS.Entities.Enums.ServiceRequestStatus Status { get; set; }

    public int? AssignedStaffId { get; set; }

    public List<SelectListItem> StaffMembers { get; set; } = new();

    [StringLength(1000)]
    public string? AdminRemarks { get; set; }

    [StringLength(2000)]
    public string? StaffNotes { get; set; }
}

public class EditProductViewModel
{
    public int ProductId { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string ModelNumber { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(1, int.MaxValue)]
    public int BrandId { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;
    public List<SelectListItem> Brands { get; set; } = new();
    public List<SelectListItem> Categories { get; set; } = new();
}

public class CategoryFormViewModel
{
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public class AdminReportsViewModel
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int TotalProducts { get; set; }
    public int ActiveProducts { get; set; }
    public int TotalRegistrations { get; set; }
    public int PendingRegistrations { get; set; }
    public int ApprovedRegistrations { get; set; }
    public int RejectedRegistrations { get; set; }
    public int TotalWarranties { get; set; }
    public int ActiveWarranties { get; set; }
    public int ExpiredWarranties { get; set; }
    public int TotalServiceRequests { get; set; }
    public int PendingServiceRequests { get; set; }
    public int CompletedServiceRequests { get; set; }
}

public class CreateStaffViewModel
{
    [Required, StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; set; }

    [Required, MinLength(8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Password must contain uppercase, lowercase and a digit.")]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}


public class AdminProfileEditViewModel
{
    [Required, StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; set; }
}

public class AdminChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8), DataType(DataType.Password)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Password must contain uppercase, lowercase and a digit.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(NewPassword))]
    public string ConfirmPassword { get; set; } = string.Empty;
}
