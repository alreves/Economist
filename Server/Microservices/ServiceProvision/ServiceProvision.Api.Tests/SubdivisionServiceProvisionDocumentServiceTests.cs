using System.Text.Json;
using Economist.Documents;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using ServiceProvision.Api.Models;
using ServiceProvision.Api.Organization;
using ServiceProvision.Api.Services;
using ServiceProvision.DataAccess;
using ServiceProvision.DataAccess.Entities;

namespace ServiceProvision.Api.Tests;

public class SubdivisionServiceProvisionDocumentServiceTests : IDisposable
{
    private readonly ServiceProvisionDbContext _dbContext;
    private readonly FakeOrganizationDirectoryClient _organization = new();
    private readonly SubdivisionServiceProvisionDocumentService _service;

    public SubdivisionServiceProvisionDocumentServiceTests()
    {
        var options = new DbContextOptionsBuilder<ServiceProvisionDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ServiceProvisionDbContext(options);
        _dbContext.ServiceProvisionDistributionMethods.Add(
            new ServiceProvisionDistributionMethod
            {
                Id = 1,
                Name = "Пропорционально доходам"
            });
        _dbContext.SaveChanges();
        _service = new SubdivisionServiceProvisionDocumentService(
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
    public async Task CreateAsync_PersistsPeriodExecutorAndAllRecipients()
    {
        var laboratory = _organization.AddSubdivision("Лаборатория");
        var therapy = _organization.AddSubdivision("Терапия");
        var surgery = _organization.AddSubdivision("Хирургия");

        var created = await _service.CreateAsync(
            new SaveSubdivisionServiceProvisionDocumentDto
            {
                ExecutorSubdivisionId = laboratory,
                DistributionMethodId = 1,
                PeriodMonth = new DateOnly(2026, 12, 15),
                RecipientSubdivisionIds = [therapy, surgery]
            },
            createdBy: "Анна Смирнова");

        Assert.StartsWith("ОУ", created.DocumentNumber);
        Assert.Equal(new DateOnly(2026, 12, 1), created.PeriodMonth);
        Assert.Equal("Лаборатория", created.ExecutorSubdivisionName);
        Assert.Equal(1, created.DistributionMethodId);
        Assert.Equal("Пропорционально доходам", created.DistributionMethodName);
        Assert.Equal(2, created.Recipients.Count);
        Assert.Equal("Анна Смирнова", created.CreatedBy);
        Assert.Null(created.UpdatedBy);
        var outbox = Assert.Single(await _dbContext.OutboxMessages.ToListAsync());
        Assert.Equal(MessagingTopics.ExpenseDistributionRegister, outbox.Topic);
        var distributionEvent = Deserialize(outbox.Payload);
        Assert.Equal(created.Id, distributionEvent.SourceDocumentId);
        Assert.Equal(laboratory, distributionEvent.SourceSubdivisionId);
        Assert.Equal(2, distributionEvent.Recipients.Count);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenExecutorAlreadyHasDocumentForMonth()
    {
        var executor = _organization.AddSubdivision("Лаборатория");
        var recipient = _organization.AddSubdivision("Терапия");
        var model = new SaveSubdivisionServiceProvisionDocumentDto
        {
            ExecutorSubdivisionId = executor,
            DistributionMethodId = 1,
            PeriodMonth = new DateOnly(2026, 12, 1),
            RecipientSubdivisionIds = [recipient]
        };

        await _service.CreateAsync(model);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CreateAsync(model));
        Assert.Single(await _dbContext.SubdivisionServiceProvisionDocuments.ToListAsync());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenExecutorIsAlsoRecipient()
    {
        var executor = _organization.AddSubdivision("Лаборатория");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveSubdivisionServiceProvisionDocumentDto
            {
                ExecutorSubdivisionId = executor,
                DistributionMethodId = 1,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [executor]
            }));

        Assert.Empty(await _dbContext.SubdivisionServiceProvisionDocuments.ToListAsync());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenDistributionMethodDoesNotExist()
    {
        var executor = _organization.AddSubdivision("Лаборатория");
        var recipient = _organization.AddSubdivision("Терапия");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveSubdivisionServiceProvisionDocumentDto
            {
                ExecutorSubdivisionId = executor,
                DistributionMethodId = 999,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [recipient]
            }));

        Assert.Empty(await _dbContext.SubdivisionServiceProvisionDocuments.ToListAsync());
    }

    [Fact]
    public async Task CreateAsync_AcceptsServiceQuantityDistributionMethod()
    {
        const string methodName = "Пропорционально количеству оказанных услуг";
        _dbContext.ServiceProvisionDistributionMethods.Add(
            new ServiceProvisionDistributionMethod
            {
                Id = 2,
                Name = methodName
            });
        await _dbContext.SaveChangesAsync();
        var executor = _organization.AddSubdivision("Лаборатория");
        var recipient = _organization.AddSubdivision("Терапия");

        var created = await _service.CreateAsync(
            new SaveSubdivisionServiceProvisionDocumentDto
            {
                ExecutorSubdivisionId = executor,
                DistributionMethodId = 2,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [recipient]
            });

        Assert.Equal(2, created.DistributionMethodId);
        Assert.Equal(methodName, created.DistributionMethodName);
        Assert.Contains(
            await _service.GetDistributionMethodsAsync(),
            x => x.Id == 2 && x.Name == methodName);
        var methods = await _service.GetMonthDistributionMethodsAsync(2026, 12);
        var monthMethod = Assert.Single(methods);
        Assert.Equal(executor, monthMethod.ExecutorSubdivisionId);
        Assert.Equal(2, monthMethod.DistributionMethodId);
    }

    [Fact]
    public async Task UpdateAsync_ReplacesRecipientsAndKeepsAuditHistory()
    {
        var executor = _organization.AddSubdivision("Лаборатория");
        var therapy = _organization.AddSubdivision("Терапия");
        var surgery = _organization.AddSubdivision("Хирургия");
        var created = await _service.CreateAsync(
            new SaveSubdivisionServiceProvisionDocumentDto
            {
                ExecutorSubdivisionId = executor,
                DistributionMethodId = 1,
                PeriodMonth = new DateOnly(2026, 11, 1),
                RecipientSubdivisionIds = [therapy]
            },
            createdBy: "Анна Смирнова");

        var updated = await _service.UpdateAsync(
            created.Id,
            new SaveSubdivisionServiceProvisionDocumentDto
            {
                ExecutorSubdivisionId = executor,
                DistributionMethodId = 1,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [surgery]
            },
            updatedBy: "Борис Иванов");

        Assert.NotNull(updated);
        Assert.Equal(surgery, Assert.Single(updated!.Recipients).SubdivisionId);
        Assert.Equal("Пропорционально доходам", updated.DistributionMethodName);
        Assert.Equal("Анна Смирнова", updated.CreatedBy);
        Assert.Equal("Борис Иванов", updated.UpdatedBy);
        Assert.Equal(1, await _dbContext.SubdivisionServiceProvisionRecipients.CountAsync());
        var events = (await _dbContext.OutboxMessages
                .OrderBy(x => x.OccurredAt)
                .ToListAsync())
            .Select(x => Deserialize(x.Payload))
            .ToList();
        Assert.Equal(2, events.Count);
        Assert.Equal(new DateOnly(2026, 12, 1), events[1].PeriodMonth);
        Assert.Equal(surgery, Assert.Single(events[1].Recipients).RecipientSubdivisionId);
    }

    [Fact]
    public async Task DeleteAsync_RemovesDocumentAndRecipients()
    {
        var executor = _organization.AddSubdivision("Лаборатория");
        var recipient = _organization.AddSubdivision("Терапия");
        var created = await _service.CreateAsync(new SaveSubdivisionServiceProvisionDocumentDto
        {
            ExecutorSubdivisionId = executor,
            DistributionMethodId = 1,
            PeriodMonth = new DateOnly(2026, 12, 1),
            RecipientSubdivisionIds = [recipient]
        });

        Assert.True(await _service.DeleteAsync(created.Id));
        Assert.Empty(await _dbContext.SubdivisionServiceProvisionDocuments.ToListAsync());
        Assert.Empty(await _dbContext.SubdivisionServiceProvisionRecipients.ToListAsync());
        var events = (await _dbContext.OutboxMessages
                .OrderBy(x => x.OccurredAt)
                .ToListAsync())
            .Select(x => Deserialize(x.Payload))
            .ToList();
        Assert.Equal(2, events.Count);
        Assert.True(events[1].Deleted);
        Assert.Empty(events[1].Recipients);
    }

    [Fact]
    public async Task Workspace_ReturnsReadyListAndFormWithOrganizationData()
    {
        var executor = _organization.AddSubdivision("Лаборатория");
        var recipient = _organization.AddSubdivision("Терапия");
        var created = await _service.CreateAsync(
            new SaveSubdivisionServiceProvisionDocumentDto
            {
                ExecutorSubdivisionId = executor,
                DistributionMethodId = 1,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [recipient]
            },
            createdBy: "Анна Смирнова");
        var workspaceService = new SubdivisionServiceProvisionWorkspaceService(
            _service,
            _organization);

        var workspace = await workspaceService.GetByMonthAsync(2026, 12);
        var form = await workspaceService.GetFormAsync(created.Id, null);
        var createForm = await workspaceService.GetFormAsync(
            null,
            new DateOnly(2026, 12, 1));

        Assert.Equal(created.Id, Assert.Single(workspace.Documents).Id);
        Assert.Equal("Пропорционально доходам", workspace.Documents[0].DistributionMethodName);
        Assert.NotNull(form);
        Assert.Equal("Анна Смирнова", form!.CreatedBy);
        Assert.Equal(1, form.DistributionMethodId);
        Assert.Equal(
            "Пропорционально доходам",
            Assert.Single(form.DistributionMethods).Name);
        Assert.Equal(2, form.Subdivisions.Count);
        Assert.Equal(recipient, Assert.Single(form.Recipients).SubdivisionId);
        Assert.NotNull(createForm);
        Assert.Equal(1, createForm!.DistributionMethodId);
        Assert.Equal(
            "Пропорционально доходам",
            Assert.Single(createForm.DistributionMethods).Name);
    }

    [Fact]
    public async Task GetRecentSubdivisionsAsync_ReturnsLatestDistinctActivity()
    {
        var laboratory = _organization.AddSubdivision("Лаборатория");
        var therapy = _organization.AddSubdivision("Терапия");
        var surgery = _organization.AddSubdivision("Хирургия");
        var first = await _service.CreateAsync(new SaveSubdivisionServiceProvisionDocumentDto
        {
            ExecutorSubdivisionId = laboratory,
            DistributionMethodId = 1,
            PeriodMonth = new DateOnly(2026, 11, 1),
            RecipientSubdivisionIds = [therapy]
        });
        var second = await _service.CreateAsync(new SaveSubdivisionServiceProvisionDocumentDto
        {
            ExecutorSubdivisionId = surgery,
            DistributionMethodId = 1,
            PeriodMonth = new DateOnly(2026, 12, 1),
            RecipientSubdivisionIds = [laboratory]
        });
        var firstEntity = await _dbContext.SubdivisionServiceProvisionDocuments
            .SingleAsync(x => x.Id == first.Id);
        var secondEntity = await _dbContext.SubdivisionServiceProvisionDocuments
            .SingleAsync(x => x.Id == second.Id);
        firstEntity.CreatedAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        secondEntity.CreatedAt = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        await _dbContext.SaveChangesAsync();

        var recent = await _service.GetRecentSubdivisionsAsync(2);

        Assert.Equal(2, recent.Count);
        Assert.Contains(recent, x => x.Id == surgery);
        Assert.Contains(recent, x => x.Id == laboratory);
        Assert.DoesNotContain(recent, x => x.Id == therapy);
    }

    [Fact]
    public async Task GetListByMonthAsync_SortsByNumberDateAndExecutor()
    {
        var firstExecutor = _organization.AddSubdivision("Яблоко");
        var secondExecutor = _organization.AddSubdivision("Абрикос");
        var recipient = _organization.AddSubdivision("Получатель");
        var first = await _service.CreateAsync(new SaveSubdivisionServiceProvisionDocumentDto
        {
            ExecutorSubdivisionId = firstExecutor,
            DistributionMethodId = 1,
            PeriodMonth = new DateOnly(2026, 12, 1),
            RecipientSubdivisionIds = [recipient]
        });
        var second = await _service.CreateAsync(new SaveSubdivisionServiceProvisionDocumentDto
        {
            ExecutorSubdivisionId = secondExecutor,
            DistributionMethodId = 1,
            PeriodMonth = new DateOnly(2026, 12, 1),
            RecipientSubdivisionIds = [recipient]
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

    private static ExpenseDistributionRegisterChangedEvent Deserialize(string payload) =>
        JsonSerializer.Deserialize<ExpenseDistributionRegisterChangedEvent>(
            payload,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

    private sealed class FakeOrganizationDirectoryClient : IOrganizationDirectoryClient
    {
        private readonly Dictionary<int, OrganizationSubdivision> _subdivisions = [];

        public int AddSubdivision(string name)
        {
            var id = _subdivisions.Count + 1;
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
