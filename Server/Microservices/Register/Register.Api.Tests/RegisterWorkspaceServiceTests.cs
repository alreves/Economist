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
            [new RegisterDocumentLine(10, "Гинекология", 5, "Аренда", 2, 600m)],
            DateTime.UtcNow));
        var service = new RegisterWorkspaceService(
            new RegisterQueryService(_dbContext),
            new FakeOrganizationDirectoryClient());

        var workspace = await service.GetByMonthAsync(2026, 1, null);

        Assert.Equal("Гинекология", Assert.Single(workspace.Subdivisions).Name);
        Assert.Equal(600m, Assert.Single(workspace.Entries).Amount);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetByMonthAsync(2026, 13, null));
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
