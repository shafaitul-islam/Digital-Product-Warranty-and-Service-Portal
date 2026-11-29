using DWS.DataAccess.Interfaces;
using DWS.Entities.Models;
using DWS.Facade.Interfaces;

namespace DWS.Facade.Services;

/// <summary>
/// Contains brand business rules and delegates persistence to Unit of Work.
/// </summary>
public sealed class BrandFacade : IBrandFacade
{
    private readonly IUnitOfWork _unitOfWork;

    public BrandFacade(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<Brand>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var brands = await _unitOfWork.Repository<Brand>()
            .GetAllAsync(cancellationToken);

        return brands
            .OrderBy(brand => brand.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<bool> CreateAsync(
        Brand brand,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(brand);

        var normalizedName = brand.Name?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return false;
        }

        var repository = _unitOfWork.Repository<Brand>();
        var existingBrands = await repository.GetAllAsync(cancellationToken);

        var alreadyExists = existingBrands.Any(existing =>
            string.Equals(
                existing.Name.Trim(),
                normalizedName,
                StringComparison.OrdinalIgnoreCase));

        if (alreadyExists)
        {
            return false;
        }

        brand.Name = normalizedName;

        await repository.AddAsync(brand, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
