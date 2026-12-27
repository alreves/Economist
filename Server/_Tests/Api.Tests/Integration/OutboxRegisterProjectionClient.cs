using System.Text.Json;
using Economist.Data.Models;
using Economist.Data.Register;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests.Integration;

public sealed class OutboxRegisterProjectionClient : IIncomeExpensesRegisterClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly EconomistDbContext _dbContext;

    public OutboxRegisterProjectionClient(EconomistDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<IncomeExpensesRegisterEntryDto>> GetByMonthAsync(
        int year,
        int month,
        int? subdivisionId = null,
        CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1);
        var entries = await ProjectAsync(cancellationToken);
        return entries
            .Where(entry => entry.OperationDate >= start
                && entry.OperationDate < end
                && (subdivisionId is null || entry.SubdivisionId == subdivisionId))
            .ToList();
    }

    public async Task<IncomeExpensesRegisterEntryDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        (await ProjectAsync(cancellationToken)).FirstOrDefault(entry => entry.Id == id);

    private async Task<List<IncomeExpensesRegisterEntryDto>> ProjectAsync(
        CancellationToken cancellationToken)
    {
        var messages = await _dbContext.OutboxMessages
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var events = messages
            .Select(message => JsonSerializer.Deserialize<RegisterDocumentChangedEvent>(
                message.Payload,
                JsonOptions))
            .Where(item => item is not null)
            .Select(item => item!)
            .ToList();
        var latestEvents = events
            .GroupBy(item => new { item.DocumentType, item.DocumentId })
            .Select(group => group.OrderByDescending(item => item.Version).First())
            .Where(item => !item.Deleted)
            .OrderByDescending(item => item.OperationDate)
            .ThenByDescending(item => item.DocumentId)
            .ToList();

        var entries = new List<IncomeExpensesRegisterEntryDto>();
        var nextId = 1;
        foreach (var document in latestEvents)
        {
            var isInput = document.DocumentType == DocumentType.IncomeExpensesInput.ToString();
            foreach (var line in document.Lines)
            {
                entries.Add(new IncomeExpensesRegisterEntryDto
                {
                    Id = nextId++,
                    DocumentType = isInput
                        ? DocumentType.IncomeExpensesInput
                        : DocumentType.ConditionallyFixedExpense,
                    DocumentId = document.DocumentId,
                    DocumentNumber = document.DocumentNumber,
                    InputId = isInput ? document.DocumentId : null,
                    ConditionallyFixedExpenseDocumentId = isInput ? null : document.DocumentId,
                    SubdivisionId = line.SubdivisionId,
                    SubdivisionName = line.SubdivisionName,
                    ArticleId = line.ArticleId,
                    ArticleName = line.ArticleName,
                    TypeId = (IncomeExpensesTypes)line.TypeId,
                    OperationDate = document.OperationDate,
                    Amount = line.Amount,
                    CreatedAt = document.OccurredAtUtc
                });
            }
        }

        return entries
            .OrderByDescending(item => item.OperationDate)
            .ThenByDescending(item => item.Id)
            .ToList();
    }
}
