// Purpose: Holds data used by the admin page and its controller.
using System;

namespace DWS.Web.UI.Models.ViewModels
{
    // ViewModel for displaying products in the admin panel.
    public class AdminProductViewModel
    {
        // Stores the product ID.
        public int ProductId { get; set; }

        // Stores the product name.
        public string Name { get; set; } = string.Empty;

        // Stores the product model number.
        public string ModelNumber { get; set; } = string.Empty;

        // Shows the product brand.
        public string BrandName { get; set; } = string.Empty;

        // Shows the product category.
        public string CategoryName { get; set; } = string.Empty;

        // Stores the product price.
        public decimal Price { get; set; }

        // Shows whether the product is active.
        public bool IsActive { get; set; }

        // Stores when the product was added.
        public DateTime CreatedAt { get; set; }
    }
}