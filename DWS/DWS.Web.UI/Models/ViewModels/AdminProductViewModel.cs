// Purpose: Holds data used by the admin page and its controller.
using System;

namespace DWS.Web.UI.Models.ViewModels
{
    // ViewModel for displaying products in the admin panel.
    public class AdminProductViewModel
    {
        // Stores the product id.
        public int ProductId { get; set; }

        // Stores the name.
        public string Name { get; set; } = string.Empty;

        // Stores the model number.
        public string ModelNumber { get; set; } = string.Empty;

        // Stores the brand name.
        public string BrandName { get; set; } = string.Empty;

        // Stores the category name.
        public string CategoryName { get; set; } = string.Empty;

        // Stores the price.
        public decimal Price { get; set; }

        // Stores the is active.
        public bool IsActive { get; set; }

        // Stores the created at.
        public DateTime CreatedAt { get; set; }
    }
}