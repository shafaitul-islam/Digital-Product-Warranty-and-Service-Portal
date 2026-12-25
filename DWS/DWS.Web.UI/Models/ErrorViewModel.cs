// Purpose: Holds error details shown on the shared error page.
namespace DWS.Web.UI.Models
{
    // Holds the details shown on the error page.
    public class ErrorViewModel
    {
        // Stores the ID of the request that caused the error.
        public string? RequestId { get; set; }

        // Shows the request ID only when it is not empty.
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
