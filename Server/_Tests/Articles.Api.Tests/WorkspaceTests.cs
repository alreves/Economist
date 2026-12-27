using Articles.Api.Controllers;
using Articles.Api.Models;
using Articles.Api.Services;
using Articles.DataAccess;
using Articles.DataAccess.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Articles.Api.Tests;

public class WorkspaceTests
{
    [Fact]
    public async Task Workspace_ReturnsChildrenPathAndAllItems()
    {
        var options = new DbContextOptionsBuilder<ArticlesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new ArticlesDbContext(options);
        var service = new IncomeExpensesItemService(dbContext);
        var root = await service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Расходы",
            IsFolder = true
        });
        var child = await service.CreateAsync(new SaveIncomeExpensesItemDto
        {
            Name = "Аренда",
            TypeId = IncomeExpensesTypes.Expenses,
            ParentId = root.Id
        });
        var controller = new UiWorkspacesController(service);

        var result = await controller.GetIncomeExpensesItems(root.Id, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var workspace = Assert.IsType<IncomeExpensesItemsWorkspaceDto>(ok.Value);
        Assert.Equal(child.Id, Assert.Single(workspace.Children).Id);
        Assert.Equal([root.Id], workspace.Path.Select(x => x.Id));
        Assert.Equal(2, workspace.All.Count);
    }
}
