// Purpose: Holds form data sent from a page to its controller.

using System.ComponentModel.DataAnnotations;

namespace DWS.Web.UI.Models.ViewModels;

// Holds the information submitted through the user registration form.
public class RegisterViewModel
{
    // Allows a visitor to choose a user or service staff account.
    [Required(ErrorMessage = "Choose how you want to use the portal.")]
    [RegularExpression("^(Customer|ServiceStaff)$",
        ErrorMessage = "Choose Customer or Service Man.")]
    [Display(Name = "Register as")]
    public string AccountType { get; set; } = "Customer";

    // Stores the full name of the user.
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, ErrorMessage = "Full name cannot exceed 100 characters.")]
    [Display(Name = "Full Name")]
    // Stores the full name.
    public string FullName { get; set; } = string.Empty;

    // Stores the user's email address.
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    // Stores the email.
    public string Email { get; set; } = string.Empty;

    // Stores the user's phone number.
    [Phone(ErrorMessage = "Enter a valid phone number.")]
    [Display(Name = "Phone Number")]
    // Stores the phone number.
    public string? PhoneNumber { get; set; }

    // Stores the password chosen by the user.
    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 8,
        ErrorMessage = "Password must be at least 8 characters long.")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Password must include an uppercase letter, a lowercase letter and a number.")]
    [DataType(DataType.Password)]
    // Stores the password.
    public string Password { get; set; } = string.Empty;

    // Confirms that the user entered the intended password.
    [Required(ErrorMessage = "Please confirm your password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password),
        ErrorMessage = "Password and confirm password do not match.")]
    [Display(Name = "Confirm Password")]
    // Stores the confirm password.
    public string ConfirmPassword { get; set; } = string.Empty;
}
