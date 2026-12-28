using ActualServiceQuantities.Api.Models;
using ActualServiceQuantities.Api.Services;
using ActualServiceQuantities.DataAccess;
using ActualServiceQuantities.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace ActualServiceQuantities.Api.Tests;

public class ProvidedServiceServiceTests : IDisposable
{
    private readonly ActualServiceQuantitiesDbContext _dbContext;
    private readonly ProvidedServiceService _service;

    public ProvidedServiceServiceTests()
    {
        var options = new DbContextOptionsBuilder<ActualServiceQuantitiesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ActualServiceQuantitiesDbContext(options);
        _service = new ProvidedServiceService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task CreateAndMoveAsync_PreservesHierarchyAndRejectsCycles()
    {
        var root = await _service.CreateAsync(new SaveProvidedServiceDto
        {
            Name = "Лабораторные",
            IsFolder = true
        });
        var childFolder = await _service.CreateAsync(new SaveProvidedServiceDto
        {
            Name = "Биохимия",
            IsFolder = true,
            ParentId = root.Id
        });
        var service = await _service.CreateAsync(new SaveProvidedServiceDto
        {
            Name = "Глюкоза",
            IsFolder = false,
            ParentId = childFolder.Id
        });

        var moved = await _service.UpdateAsync(service.Id, new SaveProvidedServiceDto
        {
            Name = service.Name,
            IsFolder = false,
            ParentId = root.Id
        });

        Assert.NotNull(moved);
        Assert.Equal(root.Id, moved!.ParentId);
        var path = await _service.GetPathAsync(service.Id);
        Assert.NotNull(path);
        Assert.Equal([root.Id, service.Id], path!.Select(x => x.Id));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateAsync(root.Id, new SaveProvidedServiceDto
            {
                Name = root.Name,
                IsFolder = true,
                ParentId = childFolder.Id
            }));
    }

    [Fact]
    public async Task CreateAsync_RejectsServiceAsParent()
    {
        var service = await _service.CreateAsync(new SaveProvidedServiceDto
        {
            Name = "Консультация",
            IsFolder = false
        });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveProvidedServiceDto
            {
                Name = "Повторная консультация",
                IsFolder = false,
                ParentId = service.Id
            }));
    }

    [Fact]
    public async Task UpdateAsync_RejectsConvertingFolderWithChildren()
    {
        var folder = await _service.CreateAsync(new SaveProvidedServiceDto
        {
            Name = "Диагностика",
            IsFolder = true
        });
        await _service.CreateAsync(new SaveProvidedServiceDto
        {
            Name = "УЗИ",
            IsFolder = false,
            ParentId = folder.Id
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdateAsync(folder.Id, new SaveProvidedServiceDto
            {
                Name = folder.Name,
                IsFolder = false
            }));
    }

    [Fact]
    public async Task DeleteAsync_RejectsServicesUsedByDocuments()
    {
        var service = await _service.CreateAsync(new SaveProvidedServiceDto
        {
            Name = "Перевязка",
            IsFolder = false
        });
        _dbContext.ActualServiceQuantityDocuments.Add(new ActualServiceQuantityDocument
        {
            Id = 1,
            PeriodMonth = new DateOnly(2026, 12, 1),
            SourceSubdivisionId = 10,
            SourceSubdivisionName = "Хирургия",
            ProvidedServiceId = service.Id,
            ProvidedServiceName = service.Name,
            DocumentNumber = "КУ000001",
            DocumentNumberYear = 2026,
            CreatedAt = DateTime.UtcNow
        });
        await _dbContext.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.DeleteAsync(service.Id));

        Assert.NotNull(await _service.GetByIdAsync(service.Id));
    }
}
