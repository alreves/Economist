using Economist.Documents;
using Economist.Messaging;
using Microsoft.EntityFrameworkCore;
using Register.Api.Organization;
using Register.Api.Services;
using Register.DataAccess;

namespace Register.Api.Tests;

public class RegisterWorkspaceServiceTests : IDisposable
{
    private readonly RegisterDbContext _dbContext;

    public RegisterWorkspaceServiceTests()
    {
        var options = new DbContextOptionsBuilder<RegisterDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new RegisterDbContext(options);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task Workspace_ReturnsSubdivisionsAndMonthEntries()
    {
        await new RegisterProjectionApplier(_dbContext).ApplyAsync(new RegisterDocumentChangedEvent(
            Guid.NewGuid(),
            "IncomeExpensesInput",
            54043195528445953,
            "ВД000001",
            1,
            false,
            new DateOnly(2026, 1, 15),
            [new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 600m, 1)],
            DateTime.UtcNow));
        var service = new RegisterWorkspaceService(
            new RegisterQueryService(_dbContext),
            new FakeOrganizationDirectoryClient());

        var workspace = await service.GetByMonthAsync(2026, 1, null);

        Assert.Equal("Гинекология", Assert.Single(workspace.Subdivisions).Name);
        Assert.Equal(600m, Assert.Single(workspace.Entries).Amount);
        Assert.Equal((int)DocumentType.IncomeExpensesInput, workspace.Entries[0].DocumentType);
        Assert.Equal("Ввод расхода", workspace.Entries[0].DocumentTypeName);
        Assert.Equal((int)IncomeExpenseKind.Own, workspace.Entries[0].IncomeExpenseKindId);
        Assert.Equal("Собственные", workspace.Entries[0].IncomeExpenseKindName);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetByMonthAsync(2026, 13, null));
    }

    [Fact]
    public async Task Workspace_IdentifiesServiceCostCalculationSource()
    {
        await new RegisterProjectionApplier(_dbContext).ApplyAsync(new RegisterDocumentChangedEvent(
            Guid.NewGuid(),
            DocumentType.ServiceCostCalculationDocument.ToString(),
            648518346341351425,
            "РС000001",
            2,
            false,
            new DateOnly(2026, 1, 1),
            [new RegisterDocumentLine(
                10,
                "Гинекология",
                8,
                "Стоимость услуг",
                2,
                1250.50m,
                1,
                1,
                "Лаборатория крови")],
            DateTime.UtcNow));
        var service = new RegisterWorkspaceService(
            new RegisterQueryService(_dbContext),
            new FakeOrganizationDirectoryClient());

        var workspace = await service.GetByMonthAsync(2026, 1, null);

        var entry = Assert.Single(workspace.Entries);
        Assert.Equal((int)DocumentType.ServiceCostCalculationDocument, entry.DocumentType);
        Assert.Equal("Расчёт стоимости услуг", entry.DocumentTypeName);
        Assert.Equal((int)IncomeExpenseKind.Own, entry.IncomeExpenseKindId);
        Assert.Equal("Собственные", entry.IncomeExpenseKindName);
        Assert.Equal(1, entry.SourceSubdivisionId);
        Assert.Equal("Лаборатория крови", entry.SourceSubdivisionName);
        Assert.Null(entry.ConditionallyFixedExpenseDocumentId);
    }

    [Fact]
    public async Task Workspace_SortsByDateSubdivisionAndSourceSubdivision()
    {
        var applier = new RegisterProjectionApplier(_dbContext);
        await applier.ApplyAsync(new RegisterDocumentChangedEvent(
            Guid.NewGuid(),
            "IncomeExpensesInput",
            1,
            "ВД000001",
            1,
            false,
            new DateOnly(2026, 1, 10),
            [new RegisterDocumentLine(1, "Яблоко", 1, "Аренда", 2, 100m, 1, 1, "Яблоко")],
            DateTime.UtcNow));
        await applier.ApplyAsync(new RegisterDocumentChangedEvent(
            Guid.NewGuid(),
            "IncomeExpensesInput",
            2,
            "ВД000002",
            1,
            false,
            new DateOnly(2026, 1, 5),
            [new RegisterDocumentLine(2, "Абрикос", 1, "Аренда", 2, 100m, 1, 2, "Береза")],
            DateTime.UtcNow));
        var service = new RegisterWorkspaceService(
            new RegisterQueryService(_dbContext),
            new FakeOrganizationDirectoryClient());

        var byDate = await service.GetByMonthAsync(
            2026,
            1,
            null,
            RegisterListSortField.Date,
            DocumentSortDirection.Ascending);
        var bySubdivision = await service.GetByMonthAsync(
            2026,
            1,
            null,
            RegisterListSortField.Subdivision,
            DocumentSortDirection.Ascending);
        var bySource = await service.GetByMonthAsync(
            2026,
            1,
            null,
            RegisterListSortField.SourceSubdivision,
            DocumentSortDirection.Ascending);

        Assert.Equal([2, 1], byDate.Entries.Select(x => x.SubdivisionId));
        Assert.Equal([2, 1], bySubdivision.Entries.Select(x => x.SubdivisionId));
        Assert.Equal([2, 1], bySource.Entries.Select(x => x.SubdivisionId));
    }

    private sealed class FakeOrganizationDirectoryClient : IOrganizationDirectoryClient
    {
        public Task<IReadOnlyList<RegisterOrganizationSubdivision>> GetAllSubdivisionsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RegisterOrganizationSubdivision>>(
            [
                new RegisterOrganizationSubdivision(5, "Корпуса", true),
                new RegisterOrganizationSubdivision(10, "Гинекология", false)
            ]);
    }
}
