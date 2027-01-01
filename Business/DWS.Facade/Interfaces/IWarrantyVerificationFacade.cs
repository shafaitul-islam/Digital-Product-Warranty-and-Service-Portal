// Purpose: Defines the business operation used to verify a warranty QR token.
using DWS.Facade.Models;

namespace DWS.Facade.Interfaces;

public interface IWarrantyVerificationFacade
{
    Task<WarrantyVerificationResult?> VerifyAsync(
        string token,
        CancellationToken cancellationToken = default);
}
