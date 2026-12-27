using Economist.Data.Models;
using Economist.Data.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests.Integration;

internal static class OrganizationTestData
{
    public static async Task<SubdivisionDto> CreateSubdivisionAsync(
        this ApiTestFactory factory,
        string name)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ISubdivisionService>();
        return await service.CreateAsync(new SaveSubdivisionDto { Name = name });
    }

    public static async Task<SubdivisionCharacteristicDto> CreateCharacteristicAsync(
        this ApiTestFactory factory,
        string name,
        string? unit)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ISubdivisionCharacteristicService>();
        return await service.CreateAsync(new SaveSubdivisionCharacteristicDto
        {
            Name = name,
            Unit = unit
        });
    }

    public static async Task<SubdivisionCharacteristicDto?> UpdateCharacteristicAsync(
        this ApiTestFactory factory,
        int id,
        SaveSubdivisionCharacteristicDto model)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ISubdivisionCharacteristicService>();
        return await service.UpdateAsync(id, model);
    }

    public static async Task<SubdivisionCharacteristicDocumentDto> CreateCharacteristicDocumentAsync(
        this ApiTestFactory factory,
        SaveSubdivisionCharacteristicDocumentDto model,
        string createdBy = "test-user")
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ISubdivisionCharacteristicDocumentService>();
        return await service.CreateAsync(model, createdBy: createdBy);
    }

    public static async Task<SubdivisionCharacteristicDocumentDto?> UpdateCharacteristicDocumentAsync(
        this ApiTestFactory factory,
        ulong id,
        SaveSubdivisionCharacteristicDocumentDto model,
        string updatedBy = "test-user")
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ISubdivisionCharacteristicDocumentService>();
        return await service.UpdateAsync(id, model, updatedBy: updatedBy);
    }

    public static async Task<IReadOnlyList<SubdivisionCharacteristicDocumentListItemDto>>
        GetCharacteristicDocumentsAsync(
            this ApiTestFactory factory,
            int? subdivisionId = null)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ISubdivisionCharacteristicDocumentService>();
        return await service.GetListAsync(subdivisionId: subdivisionId);
    }

    public static async Task<bool> DeleteCharacteristicDocumentAsync(
        this ApiTestFactory factory,
        ulong id)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ISubdivisionCharacteristicDocumentService>();
        return await service.DeleteAsync(id);
    }

    public static async Task<IReadOnlyList<SubdivisionCharacteristicRegisterEntryDto>>
        GetCharacteristicRegisterAsync(
            this ApiTestFactory factory,
            DateOnly? asOfDate = null,
            int? subdivisionId = null)
    {
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider
            .GetRequiredService<ISubdivisionCharacteristicRegisterService>();
        return await service.GetAsync(asOfDate, subdivisionId);
    }
}
