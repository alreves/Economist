using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Tests;

public class SubdivisionTaskPerformanceDocumentServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly SubdivisionTaskPerformanceDocumentService _service;

    public SubdivisionTaskPerformanceDocumentServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _service = new SubdivisionTaskPerformanceDocumentService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAsync_PersistsPeriodExecutorAndAllRecipients()
    {
        var executor = AddSubdivision("Лаборатория");
        var therapy = AddSubdivision("Терапия");
        var surgery = AddSubdivision("Хирургия");
        await _dbContext.SaveChangesAsync();

        var created = await _service.CreateAsync(
            new SaveSubdivisionTaskPerformanceDocumentDto
            {
                ExecutorSubdivisionId = executor.Id,
                PeriodMonth = new DateOnly(2026, 12, 15),
                RecipientSubdivisionIds = [therapy.Id, surgery.Id]
            },
            createdBy: "Анна Смирнова");

        Assert.Equal(new DateOnly(2026, 12, 1), created.PeriodMonth);
        Assert.Equal("Лаборатория", created.ExecutorSubdivisionName);
        Assert.Equal(2, created.Recipients.Count);
        Assert.Contains(created.Recipients, x => x.SubdivisionId == therapy.Id);
        Assert.Contains(created.Recipients, x => x.SubdivisionId == surgery.Id);
        Assert.Equal("Анна Смирнова", created.CreatedBy);
        Assert.Null(created.UpdatedBy);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenExecutorAlreadyHasDocumentForMonth()
    {
        var executor = AddSubdivision("Лаборатория");
        var recipient = AddSubdivision("Терапия");
        await _dbContext.SaveChangesAsync();
        var model = new SaveSubdivisionTaskPerformanceDocumentDto
        {
            ExecutorSubdivisionId = executor.Id,
            PeriodMonth = new DateOnly(2026, 12, 1),
            RecipientSubdivisionIds = [recipient.Id]
        };

        await _service.CreateAsync(model);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CreateAsync(model));
        Assert.Single(await _dbContext.SubdivisionTaskPerformanceDocuments.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenExecutorIsAlsoRecipient()
    {
        var executor = AddSubdivision("Лаборатория");
        await _dbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveSubdivisionTaskPerformanceDocumentDto
            {
                ExecutorSubdivisionId = executor.Id,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [executor.Id]
            }));

        Assert.Empty(await _dbContext.SubdivisionTaskPerformanceDocuments.ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_ReplacesRecipientsAndKeepsAuditHistory()
    {
        var executor = AddSubdivision("Лаборатория");
        var therapy = AddSubdivision("Терапия");
        var surgery = AddSubdivision("Хирургия");
        await _dbContext.SaveChangesAsync();
        var created = await _service.CreateAsync(
            new SaveSubdivisionTaskPerformanceDocumentDto
            {
                ExecutorSubdivisionId = executor.Id,
                PeriodMonth = new DateOnly(2026, 11, 1),
                RecipientSubdivisionIds = [therapy.Id]
            },
            createdBy: "Анна Смирнова");

        var updated = await _service.UpdateAsync(
            created.Id,
            new SaveSubdivisionTaskPerformanceDocumentDto
            {
                ExecutorSubdivisionId = executor.Id,
                PeriodMonth = new DateOnly(2026, 12, 1),
                RecipientSubdivisionIds = [surgery.Id]
            },
            updatedBy: "Борис Иванов");

        Assert.NotNull(updated);
        Assert.Equal(new DateOnly(2026, 12, 1), updated!.PeriodMonth);
        var recipient = Assert.Single(updated.Recipients);
        Assert.Equal(surgery.Id, recipient.SubdivisionId);
        Assert.Equal("Анна Смирнова", updated.CreatedBy);
        Assert.Equal("Борис Иванов", updated.UpdatedBy);
        Assert.Equal(1, await _dbContext.SubdivisionTaskPerformanceRecipients.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_RemovesDocumentAndRecipients()
    {
        var executor = AddSubdivision("Лаборатория");
        var recipient = AddSubdivision("Терапия");
        await _dbContext.SaveChangesAsync();
        var created = await _service.CreateAsync(new SaveSubdivisionTaskPerformanceDocumentDto
        {
            ExecutorSubdivisionId = executor.Id,
            PeriodMonth = new DateOnly(2026, 12, 1),
            RecipientSubdivisionIds = [recipient.Id]
        });

        var deleted = await _service.DeleteAsync(created.Id);

        Assert.True(deleted);
        Assert.Empty(await _dbContext.SubdivisionTaskPerformanceDocuments.ToListAsync());
        Assert.Empty(await _dbContext.SubdivisionTaskPerformanceRecipients.ToListAsync());
    }

    private Subdivision AddSubdivision(string name)
    {
        var subdivision = new Subdivision { Name = name, CreatedAt = DateTime.UtcNow };
        _dbContext.Subdivisions.Add(subdivision);
        return subdivision;
    }
}
