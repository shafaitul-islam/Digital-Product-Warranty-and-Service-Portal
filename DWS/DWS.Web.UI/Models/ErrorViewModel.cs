// Purpose: Holds error details shown on the shared error page.
namespace DWS.Web.UI.Models
{
    // Defines the ErrorViewModel data model.
    public class ErrorViewModel
    {
        // Stores the request id.
        public string? RequestId { get; set; }

        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
