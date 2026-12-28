using Economist.Data.Models;
using Economist.Data.Services;
using Economist.DataAccess;
using Economist.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;

namespace Economist.Data.Tests;

public class IncomeExpensesItemServiceTests : IDisposable
{
    private readonly EconomistDbContext _dbContext;
    private readonly IncomeExpensesItemService _service;

    public IncomeExpensesItemServiceTests()
    {
        var options = new DbContextOptionsBuilder<EconomistDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new EconomistDbContext(options);
        _service = new IncomeExpensesItemService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEmpty_WhenNoItems()
    {
        var result = await _service.GetAllAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetChildrenAsync_ReturnsOnlyDirectChildren()
    {
        var parent = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Parent",
            TypeId = IncomeExpensesTypes.Expenses
        });
        var child = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Child",
            TypeId = IncomeExpensesTypes.Expenses,
            ParentId = parent.Id
        });
        var root = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Root",
            TypeId = IncomeExpensesTypes.Income
        });

        var children = await _service.GetChildrenAsync(parent.Id);
        var rootChildren = await _service.GetChildrenAsync(null);

        Assert.Single(children);
        Assert.Equal(child.Id, children[0].Id);
        Assert.Equal(2, rootChildren.Count);
        Assert.Contains(rootChildren, x => x.Id == parent.Id);
        Assert.Contains(rootChildren, x => x.Id == root.Id);
    }

    [Fact]
    public async Task GetPathAsync_ReturnsAncestorsFromRoot()
    {
        var root = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Root folder",
            IsFolder = true,
            TypeId = null
        });
        var child = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Child folder",
            IsFolder = true,
            TypeId = null,
            ParentId = root.Id
        });
        var leaf = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Leaf",
            TypeId = IncomeExpensesTypes.Income,
            ParentId = child.Id
        });

        var path = await _service.GetPathAsync(leaf.Id);

        Assert.NotNull(path);
        Assert.Equal([root.Id, child.Id, leaf.Id], path!.Select(x => x.Id));
    }

    [Fact]
    public async Task CreateAsync_PersistsRootItem()
    {
        var created = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Salary",
            TypeId = IncomeExpensesTypes.Income
        });

        Assert.True(created.Id > 0);
        Assert.Equal("Salary", created.Name);
        Assert.Equal(IncomeExpensesTypes.Income, created.TypeId);
        Assert.Null(created.ParentId);

        var stored = await _dbContext.IncomeExpensesItems.FindAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal(IncomeExpensesTypes.Income, stored!.TypeId);
    }

    [Fact]
    public async Task CreateAsync_PersistsChildUnderParent()
    {
        var parent = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Expenses",
            TypeId = IncomeExpensesTypes.Expenses
        });

        var child = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Rent",
            TypeId = IncomeExpensesTypes.Expenses,
            ParentId = parent.Id
        });

        Assert.Equal(parent.Id, child.ParentId);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenParentDoesNotExist()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveIncomeExpensesItemDto
            {
                Name = "Orphan",
                TypeId = IncomeExpensesTypes.Income,
                ParentId = 999
            }));
    }

    [Fact]
    public async Task CreateAsync_PersistsFolderWithoutType()
    {
        var created = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Income folder",
            IsFolder = true,
            TypeId = null
        });

        Assert.True(created.IsFolder);
        Assert.Null(created.TypeId);

        var stored = await _dbContext.IncomeExpensesItems.FindAsync(created.Id);
        Assert.NotNull(stored);
        Assert.True(stored!.IsFolder);
        Assert.Null(stored.TypeId);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenFolderHasType()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveIncomeExpensesItemDto
            {
                Name = "Folder with type",
                IsFolder = true,
                TypeId = IncomeExpensesTypes.Income
            }));
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenNonFolderHasNoType()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateAsync(new SaveIncomeExpensesItemDto
            {
                Name = "Element without type",
                IsFolder = false,
                TypeId = null
            }));
    }

    [Fact]
    public async Task UpdateAsync_UpdatesNameTypeAndParent()
    {
        var first = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "First",
            TypeId = IncomeExpensesTypes.Income
        });
        var second = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Second",
            TypeId = IncomeExpensesTypes.Expenses
        });

        var updated = await _service.UpdateAsync(first.Id, new SaveIncomeExpensesItemDto
        {
            Name = "First updated",
            TypeId = IncomeExpensesTypes.Expenses,
            ParentId = second.Id
        });

        Assert.NotNull(updated);
        Assert.Equal("First updated", updated!.Name);
        Assert.Equal(IncomeExpensesTypes.Expenses, updated.TypeId);
        Assert.Equal(second.Id, updated.ParentId);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_Throws_WhenItemIsMadeItsOwnParent()
    {
        var item = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Self",
            TypeId = IncomeExpensesTypes.Income
        });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateAsync(item.Id, new SaveIncomeExpensesItemDto
            {
                Name = "Self",
                TypeId = IncomeExpensesTypes.Income,
                ParentId = item.Id
            }));
    }

    [Fact]
    public async Task UpdateAsync_Throws_WhenItemIsMovedUnderItsDescendant()
    {
        var parent = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Parent",
            TypeId = IncomeExpensesTypes.Income
        });
        var child = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Child",
            TypeId = IncomeExpensesTypes.Income,
            ParentId = parent.Id
        });

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.UpdateAsync(parent.Id, new SaveIncomeExpensesItemDto
            {
                Name = "Parent",
                TypeId = IncomeExpensesTypes.Income,
                ParentId = child.Id
            }));
    }

    [Fact]
    public async Task DeleteAsync_RemovesItemAndItsDescendants()
    {
        var parent = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Group",
            TypeId = IncomeExpensesTypes.Expenses
        });
        var child = await _service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Element",
            TypeId = IncomeExpensesTypes.Expenses,
            ParentId = parent.Id
        });

        var deleted = await _service.DeleteAsync(parent.Id);

        Assert.True(deleted);
        Assert.Null(await _dbContext.IncomeExpensesItems.FindAsync(parent.Id));
        Assert.Null(await _dbContext.IncomeExpensesItems.FindAsync(child.Id));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenItemDoesNotExist()
    {
        var deleted = await _service.DeleteAsync(12345);

        Assert.False(deleted);
    }
}
