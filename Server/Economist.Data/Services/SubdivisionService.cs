using Economist.Data.Models;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Services;

public class SubdivisionService : ISubdivisionService
{
    private readonly EconomistDbContext _dbContext;

    public SubdivisionService(EconomistDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SubdivisionDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var subdivisions = await _dbContext.Subdivisions
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return subdivisions.Select(MapToDto).ToList();
    }

    public async Task<SubdivisionDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var subdivision = await _dbContext.Subdivisions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return subdivision is null ? null : MapToDto(subdivision);
    }

    public async Task<SubdivisionDto> CreateAsync(SaveSubdivisionDto model, CancellationToken cancellationToken = default)
    {
        var subdivision = new Subdivision
        {
            Name = model.Name,
            Description = model.Description,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Subdivisions.Add(subdivision);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(subdivision);
    }

    public async Task<SubdivisionDto?> UpdateAsync(int id, SaveSubdivisionDto model, CancellationToken cancellationToken = default)
    {
        var subdivision = await _dbContext.Subdivisions
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (subdivision is null)
        {
            return null;
        }

        subdivision.Name = model.Name;
        subdivision.Description = model.Description;
        subdivision.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(subdivision);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var subdivision = await _dbContext.Subdivisions
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (subdivision is null)
        {
            return false;
        }

        if (await _dbContext.IncomeExpensesRegisterEntries.AnyAsync(
                x => x.SubdivisionId == id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя удалить подразделение, по которому уже зарегистрированы доходы или расходы.");
        }

        if (await _dbContext.SubdivisionCharacteristicRegisterEntries.AnyAsync(
                x => x.SubdivisionId == id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя удалить подразделение, значения характеристик которого уже сохранены в регистре.");
        }

        if (await _dbContext.SubdivisionTaskPerformanceDocuments.AnyAsync(
                x => x.ExecutorSubdivisionId == id,
                cancellationToken)
            || await _dbContext.SubdivisionTaskPerformanceRecipients.AnyAsync(
                x => x.SubdivisionId == id,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Нельзя удалить подразделение, указанное в документах выполнения задач.");
        }

        _dbContext.Subdivisions.Remove(subdivision);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static SubdivisionDto MapToDto(Subdivision subdivision) => new()
    {
        Id = subdivision.Id,
        Name = subdivision.Name,
        Description = subdivision.Description,
        CreatedAt = subdivision.CreatedAt,
        UpdatedAt = subdivision.UpdatedAt
    };
}

