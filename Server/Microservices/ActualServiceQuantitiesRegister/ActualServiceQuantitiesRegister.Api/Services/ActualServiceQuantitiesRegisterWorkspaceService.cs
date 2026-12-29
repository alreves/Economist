using ActualServiceQuantitiesRegister.Api.Models;
using ActualServiceQuantitiesRegister.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantitiesRegister.Api.Services;

public sealed class ActualServiceQuantitiesRegisterWorkspaceService
{
    private readonly ActualServiceQuantitiesRegisterDbContext _dbContext;

    public ActualServiceQuantitiesRegisterWorkspaceService(
        ActualServiceQuantitiesRegisterDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ActualServiceQuantitiesRegisterWorkspaceDto> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new ArgumentException("Некорректный период.");
        }

        var periodMonth = new DateOnly(year, month, 1);
        var entries = await _dbContext.Entries
            .AsNoTracking()
            .Where(x => x.PeriodMonth == periodMonth)
            .OrderBy(x => x.SourceSubdivisionName)
            .ThenBy(x => x.ProvidedServiceName)
            .ThenBy(x => x.RecipientSubdivisionName)
            .ThenBy(x => x.SourceDocumentNumber)
            .Select(x => new ActualServiceQuantitiesRegisterEntryDto
            {
                Id = x.Id,
                SourceDocumentId = x.SourceDocumentId.ToString(),
                SourceDocumentNumber = x.SourceDocumentNumber,
                PeriodMonth = x.PeriodMonth,
                SourceSubdivisionId = x.SourceSubdivisionId,
                SourceSubdivisionName = x.SourceSubdivisionName,
                ProvidedServiceId = x.ProvidedServiceId,
                ProvidedServiceName = x.ProvidedServiceName,
                RecipientSubdivisionId = x.RecipientSubdivisionId,
                RecipientSubdivisionName = x.RecipientSubdivisionName,
                Quantity = x.Quantity
            })
            .ToListAsync(cancellationToken);
        return new ActualServiceQuantitiesRegisterWorkspaceDto
        {
            Entries = entries
        };
    }
}
