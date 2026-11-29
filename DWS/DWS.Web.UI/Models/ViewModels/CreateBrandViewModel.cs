// Purpose: Holds form data sent from a page to its controller.
using System.ComponentModel.DataAnnotations;

namespace DWS.Web.UI.Models.ViewModels
{
    // Defines the CreateBrandViewModel form model.
    public class CreateBrandViewModel
    {
        // Stores the brand id.
        public int BrandId { get; set; }

        [Required(ErrorMessage = "Brand name is required.")]
        [StringLength(100, ErrorMessage = "Brand name cannot exceed 100 characters.")]
        // Stores the name.
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
        // Stores the description.
        public string? Description { get; set; }

        // Stores the is active.
        public bool IsActive { get; set; } = true;
    }
}