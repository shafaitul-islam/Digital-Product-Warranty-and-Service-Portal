// Purpose: Holds form data sent from a page to its controller.
using System.ComponentModel.DataAnnotations;

namespace DWS.Web.UI.Models.ViewModels
{
    // Holds the values entered in the create brand form.
    public class CreateBrandViewModel
    {
        // Stores the brand id.
        public int BrandId { get; set; }

        // Makes the brand name required.
        [Required(ErrorMessage = "Brand name is required.")]
        [StringLength(100, ErrorMessage = "Brand name cannot exceed 100 characters.")]
        // Stores the brand name.
        public string Name { get; set; } = string.Empty;

        // Limits the brand description to 500 characters.
        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
        // Stores the brand description.
        public string? Description { get; set; }

        // Sets whether this brand can be used.
        public bool IsActive { get; set; } = true;
    }
}