// Purpose: Defines the methods that a business service must provide.
using DWS.Entities.Models;

namespace DWS.Facade.Interfaces;

/// <summary>
/// Defines business operations for product brands.
/// </summary>
public interface IBrandFacade
{
    Task<IReadOnlyList<Brand>> GetAllAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a brand. Returns false when a name already exists.
    /// </summary>
    Task<bool> CreateAsync(
        Brand brand,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(
        Brand brand,
        CancellationToken cancellationToken = default);

    Task<bool> SetActiveAsync(
        int brandId,
        bool isActive,
        CancellationToken cancellationToken = default);
}
