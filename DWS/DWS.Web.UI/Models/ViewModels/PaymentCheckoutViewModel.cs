using System.ComponentModel.DataAnnotations;

namespace DWS.Web.UI.Models.ViewModels;

/// <summary>
/// Billing details collected before starting a service-request payment.
/// The amount and product details are always reloaded from the database.
/// </summary>
public class PaymentCheckoutViewModel
{
    public int ServiceRequestId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string IssueTitle { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    [Range(typeof(decimal), "0.01", "500000")]
    [Display(Name = "Amount to pay (BDT)")]
    public decimal PaymentAmount { get; set; }


    [Required, StringLength(200)]
    [Display(Name = "Billing address")]
    public string BillingAddress { get; set; } = string.Empty;

    [Required, StringLength(60)]
    [Display(Name = "City")]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(20)]
    [Display(Name = "Post code")]
    public string PostCode { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    [Display(Name = "Mobile number")]
    public string PhoneNumber { get; set; } = string.Empty;
}
