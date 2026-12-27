using Economist.Data.Models;
using Economist.Data.Services;

namespace Economist.Data.FixedExpenses;

public sealed class LocalConditionallyFixedExpenseDocumentClient
    : IConditionallyFixedExpenseDocumentClient
{
    private readonly IConditionallyFixedExpenseDocumentService _service;

    public LocalConditionallyFixedExpenseDocumentClient(
        IConditionallyFixedExpenseDocumentService service)
    {
        _service = service;
    }

    public async Task<IReadOnlyList<ConditionallyFixedExpenseDocumentListItemDto>> GetByMonthAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var documents = await _service.GetByMonthAsync(year, month, cancellationToken);
        return documents.Select(MapListItem).ToList();
    }

    public async Task<ConditionallyFixedExpenseDocumentDetailsDto?> GetByIdAsync(
        ulong id,
        CancellationToken cancellationToken = default)
    {
        var document = await _service.GetByIdAsync(id, cancellationToken);
        return document is null ? null : MapDetails(document);
    }

    public async Task<ConditionallyFixedExpenseDocumentDetailsDto> CreateAsync(
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? createdBy = null) =>
        MapDetails(await _service.CreateAsync(model, cancellationToken, createdBy));

    public async Task<ConditionallyFixedExpenseDocumentDetailsDto?> UpdateAsync(
        ulong id,
        SaveConditionallyFixedExpenseDocumentDto model,
        CancellationToken cancellationToken = default,
        string? updatedBy = null)
    {
        var document = await _service.UpdateAsync(id, model, cancellationToken, updatedBy);
        return document is null ? null : MapDetails(document);
    }

    public Task<bool> DeleteAsync(
        ulong id,
        CancellationToken cancellationToken = default) =>
        _service.DeleteAsync(id, cancellationToken);

    private static ConditionallyFixedExpenseDocumentListItemDto MapListItem(
        ConditionallyFixedExpenseDocumentDto document) => new()
    {
        Id = document.Id,
        OperationDate = document.OperationDate,
        DocumentNumber = document.DocumentNumber,
        ArticleId = document.ArticleId,
        ArticleName = document.ArticleName,
        CharacteristicId = document.CharacteristicId,
        CharacteristicName = document.CharacteristicName,
        CharacteristicUnit = document.CharacteristicUnit,
        TotalAmount = document.TotalAmount,
        SubdivisionCount = document.Allocations.Count,
        SubdivisionNames = document.Allocations
            .OrderBy(x => x.SubdivisionName)
            .Select(x => x.SubdivisionName)
            .ToList(),
        CreatedBy = document.CreatedBy,
        UpdatedBy = document.UpdatedBy
    };

    private static ConditionallyFixedExpenseDocumentDetailsDto MapDetails(
        ConditionallyFixedExpenseDocumentDto document) => new()
    {
        Id = document.Id,
        OperationDate = document.OperationDate,
        DocumentNumber = document.DocumentNumber,
        DocumentNumberYear = document.DocumentNumberYear,
        ArticleId = document.ArticleId,
        ArticleName = document.ArticleName,
        CharacteristicId = document.CharacteristicId,
        CharacteristicName = document.CharacteristicName,
        CharacteristicUnit = document.CharacteristicUnit,
        TotalAmount = document.TotalAmount,
        Allocations = document.Allocations
            .OrderBy(x => x.SubdivisionName)
            .Select(x => new ConditionallyFixedExpenseAllocationDetailsDto
            {
                Id = x.Id,
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName,
                CharacteristicValue = x.CharacteristicValue,
                Amount = x.Amount
            })
            .ToList(),
        CreatedAt = document.CreatedAt,
        CreatedBy = document.CreatedBy,
        UpdatedAt = document.UpdatedAt,
        UpdatedBy = document.UpdatedBy
    };
}
