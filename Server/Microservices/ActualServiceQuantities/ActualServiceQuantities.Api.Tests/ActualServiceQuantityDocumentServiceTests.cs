using System.Text.Json;
using Economist.Documents;
using ActualServiceQuantities.Api.Models;
using ActualServiceQuantities.Api.Organization;
using ActualServiceQuantities.Api.Services;
using ActualServiceQuantities.DataAccess;
using ActualServiceQuantities.DataAccess.Entities;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantities.Api.Tests;

public class ActualServiceQuantityDocumentServiceTests : IDisposable
{
    private readonly ActualServiceQuantitiesDbContext _dbContext;
    private readonly FakeOrganizationDirectoryClient _organization = new();
    private readonly ProvidedServiceService _providedServiceService;
    private readonly ActualServiceQuantityDocumentService _service;
    private readonly int _serviceId;

    public ActualServiceQuantityDocumentServiceTests()
    {
        var options = new DbContextOptionsBuilder<ActualServiceQuantitiesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ActualServiceQuantitiesDbContext(options);
        _providedServiceService = new ProvidedServiceService(_dbContext);
        var folder = new ProvidedService
        {
            Id = 1,
            Name = "Диагностика",
            IsFolder = true,
            CreatedAt = DateTime.UtcNow
        };
        var service = new ProvidedService
        {
            Id = 2,
            Name = "Анализ крови",
            IsFolder = false,
            ParentId = folder.Id,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.ProvidedServices.AddRange(folder, service);
        _dbContext.SaveChanges();
        _serviceId = service.Id;
        _service = new ActualServiceQuantityDocumentService(
            _dbContext,
            new DocumentIdService(_dbContext),
            new DocumentNumberService(_dbContext),
            _organization);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAsync_PersistsFractionsAndReadyDisplayData()
    {
        var surgery = _organization.AddSubdivision("Хирургия");
        var therapy = _organization.AddSubdivision("Терапия");
        var laboratory = _organization.AddSubdivision("Лаборатория");

        var created = await _service.CreateAsync(
            new SaveActualServiceQuantityDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 15),
                SourceSubdivisionId = laboratory,
                ProvidedServiceId = _serviceId,
                Lines =
                [
                    new() { RecipientSubdivisionId = surgery, Quantity = 1.25m },
                    new() { RecipientSubdivisionId = therapy, Quantity = 2.34567m }
                ]
            },
            createdBy: "Анна Смирнова");

        Assert.StartsWith("КУ", created.DocumentNumber);
        Assert.Equal(new DateOnly(2026, 12, 1), created.PeriodMonth);
        Assert.Equal("Анализ крови", created.ProvidedServiceName);
        Assert.Equal("Анна Смирнова", created.CreatedBy);
        Assert.Null(created.UpdatedBy);
        Assert.Equal(1.25m, created.Lines.Single(x => x.RecipientSubdivisionId == surgery).Quantity);
        Assert.Equal(2.3457m, created.Lines.Single(x => x.RecipientSubdivisionId == therapy).Quantity);
        var outboxMessages = await _dbContext.OutboxMessages.ToListAsync();
        Assert.Equal(2, outboxMessages.Count);
        var outbox = Assert.Single(
            outboxMessages,
            x => x.Topic == MessagingTopics.ActualServiceQuantitiesRegister);
        var integrationEvent = Deserialize(outbox.Payload);
        Assert.Equal(created.Id, integrationEvent.DocumentId);
        Assert.False(integrationEvent.Deleted);
        Assert.Equal(2, integrationEvent.Lines.Count);
        Assert.Equal(2.3457m, integrationEvent.Lines.Single(
            x => x.RecipientSubdivisionId == therapy).Quantity);
        var distributionOutbox = Assert.Single(
            outboxMessages,
            x => x.Topic == MessagingTopics.ExpenseDistributionRegister);
        var distributionEvent = DeserializeDistribution(distributionOutbox.Payload);
        Assert.Equal(created.Id, distributionEvent.SourceDocumentId);
        Assert.Equal(2, distributionEvent.Recipients.Count);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateRecipientAndSourceAsRecipient()
    {
        var source = _organization.AddSubdivision("Лаборатория");
        var recipient = _organization.AddSubdivision("Терапия");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1),
                SourceSubdivisionId = source,
                ProvidedServiceId = _serviceId,
                Lines =
                [
                    new() { RecipientSubdivisionId = recipient, Quantity = 1 },
                    new() { RecipientSubdivisionId = recipient, Quantity = 2 }
                ]
            }));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1),
                SourceSubdivisionId = source,
                ProvidedServiceId = _serviceId,
                Lines = [new() { RecipientSubdivisionId = source, Quantity = 1 }]
            }));
    }

    [Fact]
    public async Task CreateAsync_AllowsMultipleDocumentsForSourceWithDistinctRecipients()
    {
        var source = _organization.AddSubdivision("Лаборатория");
        var firstRecipient = _organization.AddSubdivision("Терапия");
        var secondRecipient = _organization.AddSubdivision("Хирургия");

        var first = await _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = source,
            ProvidedServiceId = _serviceId,
            Lines = [new() { RecipientSubdivisionId = firstRecipient, Quantity = 1 }]
        });
        var second = await _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = source,
            ProvidedServiceId = _serviceId,
            Lines = [new() { RecipientSubdivisionId = secondRecipient, Quantity = 2 }]
        });

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, await _dbContext.ActualServiceQuantityDocuments.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_RejectsAlreadyRegisteredSourceRecipientPairInMonth()
    {
        var source = _organization.AddSubdivision("Лаборатория");
        var recipient = _organization.AddSubdivision("Терапия");

        await _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = source,
            ProvidedServiceId = _serviceId,
            Lines = [new() { RecipientSubdivisionId = recipient, Quantity = 1 }]
        });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1),
                SourceSubdivisionId = source,
                ProvidedServiceId = _serviceId,
                Lines = [new() { RecipientSubdivisionId = recipient, Quantity = 2 }]
            }));

        Assert.Contains("уже зарегистрированы получатели", exception.Message);
        Assert.Single(await _dbContext.ActualServiceQuantityDocuments.ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_RejectsRecipientAlreadyUsedByAnotherSourceDocumentInMonth()
    {
        var source = _organization.AddSubdivision("Лаборатория");
        var firstRecipient = _organization.AddSubdivision("Терапия");
        var occupiedRecipient = _organization.AddSubdivision("Хирургия");
        await _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = source,
            ProvidedServiceId = _serviceId,
            Lines = [new() { RecipientSubdivisionId = occupiedRecipient, Quantity = 1 }]
        });
        var second = await _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = source,
            ProvidedServiceId = _serviceId,
            Lines = [new() { RecipientSubdivisionId = firstRecipient, Quantity = 1 }]
        });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateAsync(
                second.Id,
                new SaveActualServiceQuantityDocumentDto
                {
                    PeriodMonth = new DateOnly(2026, 12, 1),
                    SourceSubdivisionId = source,
                    ProvidedServiceId = _serviceId,
                    Lines = [new() { RecipientSubdivisionId = occupiedRecipient, Quantity = 2 }]
                }));

        Assert.Contains("уже зарегистрированы получатели", exception.Message);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesLinesAndKeepsAuditHistory()
    {
        var source = _organization.AddSubdivision("Лаборатория");
        var firstRecipient = _organization.AddSubdivision("Терапия");
        var secondRecipient = _organization.AddSubdivision("Хирургия");
        var created = await _service.CreateAsync(
            new SaveActualServiceQuantityDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 11, 1),
                SourceSubdivisionId = source,
                ProvidedServiceId = _serviceId,
                Lines = [new() { RecipientSubdivisionId = firstRecipient, Quantity = 1 }]
            },
            createdBy: "Анна Смирнова");

        var updated = await _service.UpdateAsync(
            created.Id,
            new SaveActualServiceQuantityDocumentDto
            {
                PeriodMonth = new DateOnly(2026, 12, 1),
                SourceSubdivisionId = source,
                ProvidedServiceId = _serviceId,
                Lines = [new() { RecipientSubdivisionId = secondRecipient, Quantity = 3.75m }]
            },
            updatedBy: "Борис Иванов");

        Assert.NotNull(updated);
        Assert.Equal("Анна Смирнова", updated!.CreatedBy);
        Assert.Equal("Борис Иванов", updated.UpdatedBy);
        Assert.Equal(3.75m, Assert.Single(updated.Lines).Quantity);
        Assert.Equal(1, await _dbContext.ActualServiceQuantityLines.CountAsync());
        var events = (await _dbContext.OutboxMessages
                .Where(x => x.Topic == MessagingTopics.ActualServiceQuantitiesRegister)
                .OrderBy(x => x.OccurredAt)
                .ToListAsync())
            .Select(x => Deserialize(x.Payload))
            .ToList();
        Assert.Equal(2, events.Count);
        Assert.True(events[1].Version > events[0].Version);
        Assert.Equal(3.75m, Assert.Single(events[1].Lines).Quantity);
    }

    [Fact]
    public async Task Workspace_ReturnsReadyDocumentsCatalogAndFormOptions()
    {
        var source = _organization.AddSubdivision("Лаборатория");
        var recipient = _organization.AddSubdivision("Терапия");
        var created = await _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = source,
            ProvidedServiceId = _serviceId,
            Lines = [new() { RecipientSubdivisionId = recipient, Quantity = 1.5m }]
        });
        var workspaceService = new ActualServiceQuantityWorkspaceService(
            _service,
            _providedServiceService,
            _organization);

        var workspace = await workspaceService.GetByMonthAsync(2026, 12, null);
        var form = await workspaceService.GetFormAsync(created.Id, null);
        var monthTotals = await _service.GetMonthTotalsAsync(2026, 12);
        var createForm = await workspaceService.GetFormAsync(
            null,
            new DateOnly(2026, 12, 1));

        var row = Assert.Single(workspace.Documents);
        Assert.Equal("КУ000001", row.DocumentNumber);
        Assert.Equal(1.5m, row.TotalQuantity);
        var total = Assert.Single(monthTotals);
        Assert.Equal(source, total.SourceSubdivisionId);
        Assert.Equal(recipient, total.RecipientSubdivisionId);
        Assert.Equal(1.5m, total.Quantity);
        Assert.Equal(2, workspace.Services.All.Count);
        Assert.NotNull(form);
        Assert.Equal("Диагностика / Анализ крови", Assert.Single(form!.Services).FullPath);
        Assert.Equal(source, form.SourceSubdivisionId);
        Assert.Equal(recipient, Assert.Single(form.Lines).RecipientSubdivisionId);
        Assert.NotNull(createForm);
        Assert.Equal(_serviceId, createForm!.ProvidedServiceId);
        Assert.Equal(1, Assert.Single(createForm.Lines).Quantity);
    }

    [Fact]
    public async Task GetListByMonthAsync_SortsByNumberDateAndSourceSubdivision()
    {
        var firstSource = _organization.AddSubdivision("Яблоко");
        var secondSource = _organization.AddSubdivision("Абрикос");
        var firstRecipient = _organization.AddSubdivision("Получатель 1");
        var secondRecipient = _organization.AddSubdivision("Получатель 2");
        var first = await _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = firstSource,
            ProvidedServiceId = _serviceId,
            Lines = [new() { RecipientSubdivisionId = firstRecipient, Quantity = 1 }]
        });
        var second = await _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = secondSource,
            ProvidedServiceId = _serviceId,
            Lines = [new() { RecipientSubdivisionId = secondRecipient, Quantity = 1 }]
        });

        var byNumber = await _service.GetListByMonthAsync(
            2026,
            12,
            DocumentListSortField.Number,
            DocumentSortDirection.Ascending);
        var byDate = await _service.GetListByMonthAsync(
            2026,
            12,
            DocumentListSortField.Date,
            DocumentSortDirection.Ascending);
        var bySubdivision = await _service.GetListByMonthAsync(
            2026,
            12,
            DocumentListSortField.Subdivision,
            DocumentSortDirection.Ascending);

        Assert.Equal([first.Id, second.Id], byNumber.Select(x => x.Id));
        Assert.Equal([first.Id, second.Id], byDate.Select(x => x.Id));
        Assert.Equal([second.Id, first.Id], bySubdivision.Select(x => x.Id));
    }

    [Fact]
    public async Task DeleteAsync_RemovesDocumentAndLines()
    {
        var source = _organization.AddSubdivision("Лаборатория");
        var recipient = _organization.AddSubdivision("Терапия");
        var created = await _service.CreateAsync(new SaveActualServiceQuantityDocumentDto
        {
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = source,
            ProvidedServiceId = _serviceId,
            Lines = [new() { RecipientSubdivisionId = recipient, Quantity = 1 }]
        });

        Assert.True(await _service.DeleteAsync(created.Id));
        Assert.Empty(await _dbContext.ActualServiceQuantityDocuments.ToListAsync());
        Assert.Empty(await _dbContext.ActualServiceQuantityLines.ToListAsync());
        var events = (await _dbContext.OutboxMessages
                .Where(x => x.Topic == MessagingTopics.ActualServiceQuantitiesRegister)
                .OrderBy(x => x.OccurredAt)
                .ToListAsync())
            .Select(x => Deserialize(x.Payload))
            .ToList();
        Assert.Equal(2, events.Count);
        Assert.True(events[1].Deleted);
        Assert.Empty(events[1].Lines);
    }

    private static ActualServiceQuantityRegisterChangedEvent Deserialize(string payload) =>
        JsonSerializer.Deserialize<ActualServiceQuantityRegisterChangedEvent>(
            payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    private static ExpenseDistributionRegisterChangedEvent DeserializeDistribution(
        string payload) =>
        JsonSerializer.Deserialize<ExpenseDistributionRegisterChangedEvent>(
            payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    private sealed class FakeOrganizationDirectoryClient : IOrganizationDirectoryClient
    {
        private readonly Dictionary<int, OrganizationSubdivision> _subdivisions = [];

        public int AddSubdivision(string name)
        {
            var id = _subdivisions.Count + 10;
            _subdivisions[id] = new OrganizationSubdivision(id, name, false);
            return id;
        }

        public Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrganizationSubdivision>>(
                _subdivisions.Values.OrderBy(x => x.Name).ToList());

        public Task<IReadOnlyDictionary<int, OrganizationSubdivision>> GetSubdivisionsAsync(
            IReadOnlyCollection<int> ids,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<int, OrganizationSubdivision>>(
                _subdivisions.Where(x => ids.Contains(x.Key)).ToDictionary(x => x.Key, x => x.Value));
    }
}
