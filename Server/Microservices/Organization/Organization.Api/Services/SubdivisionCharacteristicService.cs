using Organization.Api.Models;
using Organization.DataAccess;
using Organization.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Organization.Api.Services;

public class SubdivisionCharacteristicService : ISubdivisionCharacteristicService
{
    private readonly OrganizationDbContext _dbContext;

    public SubdivisionCharacteristicService(OrganizationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SubdivisionCharacteristicDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var characteristics = await _dbContext.SubdivisionCharacteristics
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return characteristics.Select(MapToDto).ToList();
    }

    public async Task<SubdivisionCharacteristicDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var characteristic = await _dbContext.SubdivisionCharacteristics
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return characteristic is null ? null : MapToDto(characteristic);
    }

    public async Task<SubdivisionCharacteristicDto> CreateAsync(
        SaveSubdivisionCharacteristicDto model,
        CancellationToken cancellationToken = default)
    {
        var (name, unit) = NormalizeAndValidate(model);
        await EnsureNameIsUniqueAsync(name, null, cancellationToken);

        var characteristic = new SubdivisionCharacteristic
        {
            Name = name,
            Unit = unit,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.SubdivisionCharacteristics.Add(characteristic);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(characteristic);
    }

    public async Task<SubdivisionCharacteristicDto?> UpdateAsync(
        int id,
        SaveSubdivisionCharacteristicDto model,
        CancellationToken cancellationToken = default)
    {
        var characteristic = await _dbContext.SubdivisionCharacteristics
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (characteristic is null)
        {
            return null;
        }

        var (name, unit) = NormalizeAndValidate(model);
        await EnsureNameIsUniqueAsync(name, id, cancellationToken);

        characteristic.Name = name;
        characteristic.Unit = unit;
        characteristic.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(characteristic);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var characteristic = await _dbContext.SubdivisionCharacteristics
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (characteristic is null)
        {
            return false;
        }

        var isUsed = await _dbContext.SubdivisionCharacteristicRegisterEntries
            .AnyAsync(x => x.CharacteristicId == id, cancellationToken)
            || await _dbContext.SubdivisionCharacteristicDocumentLines
                .AnyAsync(x => x.CharacteristicId == id, cancellationToken);

        if (isUsed)
        {
            throw new InvalidOperationException(
                "Нельзя удалить характеристику, значения которой уже сохранены в регистре.");
        }

        _dbContext.SubdivisionCharacteristics.Remove(characteristic);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task EnsureNameIsUniqueAsync(
        string name,
        int? exceptId,
        CancellationToken cancellationToken)
    {
        var normalizedName = name.ToLower();
        var exists = await _dbContext.SubdivisionCharacteristics
            .AnyAsync(
                x => (!exceptId.HasValue || x.Id != exceptId.Value)
                    && x.Name.ToLower() == normalizedName,
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException("Характеристика с таким наименованием уже существует.");
        }
    }

    private static (string Name, string? Unit) NormalizeAndValidate(
        SaveSubdivisionCharacteristicDto model)
    {
        var name = model.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Укажите наименование характеристики.", nameof(model));
        }

        if (name.Length > 200)
        {
            throw new ArgumentException(
                "Наименование характеристики не должно превышать 200 символов.",
                nameof(model));
        }

        var unit = string.IsNullOrWhiteSpace(model.Unit) ? null : model.Unit.Trim();
        if (unit is { Length: > 50 })
        {
            throw new ArgumentException(
                "Единица измерения не должна превышать 50 символов.",
                nameof(model));
        }

        return (name, unit);
    }

    private static SubdivisionCharacteristicDto MapToDto(
        SubdivisionCharacteristic characteristic) => new()
    {
        Id = characteristic.Id,
        Name = characteristic.Name,
        Unit = characteristic.Unit,
        CreatedAt = characteristic.CreatedAt,
        UpdatedAt = characteristic.UpdatedAt
    };
}
