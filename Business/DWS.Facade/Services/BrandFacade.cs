// Purpose: Applies brand rules and saves brand data through Unit of Work.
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

    // Gets get all async.
    public async Task<IReadOnlyList<Brand>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var brands = await _unitOfWork.Repository<Brand>()
            .GetAllAsync(cancellationToken);

        return brands
            .OrderBy(brand => brand.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    // Creates or saves create async.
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

    // Updates update async.
    public async Task<bool> UpdateAsync(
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
        var existing = await repository.GetByIdAsync(
            brand.BrandId, cancellationToken);

        if (existing == null)
        {
            return false;
        }

        var allBrands = await repository.GetAllAsync(cancellationToken);
        var duplicate = allBrands.Any(item =>
            item.BrandId != brand.BrandId &&
            string.Equals(item.Name.Trim(), normalizedName,
                StringComparison.OrdinalIgnoreCase));

        if (duplicate)
        {
            return false;
        }

        existing.Name = normalizedName;
        existing.Description = brand.Description?.Trim();
        existing.IsActive = brand.IsActive;
        repository.Update(existing);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    // Updates set active async.
    public async Task<bool> SetActiveAsync(
        int brandId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Brand>();
        var existing = await repository.GetByIdAsync(
            brandId, cancellationToken);

        if (existing == null)
        {
            return false;
        }

        existing.IsActive = isActive;
        repository.Update(existing);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

}
