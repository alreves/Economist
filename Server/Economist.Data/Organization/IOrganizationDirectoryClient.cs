using System.Text.Json.Serialization;
using Economist.Data.Models;

namespace Economist.Data.Organization;

public sealed record OrganizationSubdivision(
    int Id,
    string Name,
    bool IsFolder,
    string? Description = null,
    int? ParentId = null,
    DateTime CreatedAt = default,
    DateTime? UpdatedAt = null);

public sealed record OrganizationCharacteristic(
    int Id,
    string Name,
    string? Unit);

public sealed record OrganizationCharacteristicDocument(
    [property: JsonConverter(typeof(UInt64StringJsonConverter))]
    ulong Id,
    string DocumentNumber,
    int DocumentNumberYear,
    DateOnly EffectiveDate,
    IReadOnlyList<OrganizationCharacteristicDocumentLine> Lines,
    DateTime CreatedAt,
    string? CreatedBy,
    DateTime? UpdatedAt,
    string? UpdatedBy);

public sealed record OrganizationCharacteristicDocumentListItem(
    [property: JsonConverter(typeof(UInt64StringJsonConverter))]
    ulong Id,
    string DocumentNumber,
    int DocumentNumberYear,
    DateOnly EffectiveDate,
    string? CreatedBy,
    string? UpdatedBy);

public sealed record OrganizationCharacteristicDocumentLine(
    int Id,
    int SubdivisionId,
    string SubdivisionName,
    int CharacteristicId,
    string CharacteristicName,
    string? Unit,
    decimal Value);

public sealed record OrganizationCharacteristicRegisterEntry(
    [property: JsonConverter(typeof(UInt64StringJsonConverter))]
    ulong Id,
    [property: JsonConverter(typeof(UInt64StringJsonConverter))]
    ulong DocumentId,
    string DocumentNumber,
    int SubdivisionId,
    string SubdivisionName,
    int CharacteristicId,
    string CharacteristicName,
    string? Unit,
    DateOnly EffectiveDate,
    decimal Value);

public sealed record OrganizationSubdivisionWorkspace(
    IReadOnlyList<OrganizationSubdivision> Children,
    IReadOnlyList<OrganizationSubdivision> Path,
    IReadOnlyList<OrganizationSubdivision> All);

public interface IOrganizationDirectoryClient
{
    Task<OrganizationSubdivision?> GetSubdivisionAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, OrganizationSubdivision>> GetSubdivisionsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationSubdivision>> GetAllSubdivisionsAsync(
        CancellationToken cancellationToken = default);

    Task<OrganizationSubdivisionWorkspace> GetSubdivisionWorkspaceAsync(
        int? parentId,
        CancellationToken cancellationToken = default);

    Task<OrganizationCharacteristic?> GetCharacteristicAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationCharacteristic>> GetCharacteristicsAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationCharacteristicDocumentListItem>> GetCharacteristicDocumentsAsync(
        CancellationToken cancellationToken = default);

    Task<OrganizationCharacteristicDocument?> GetCharacteristicDocumentAsync(
        ulong id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrganizationCharacteristicRegisterEntry>> GetCharacteristicRegisterAsync(
        DateOnly? asOfDate,
        int? subdivisionId = null,
        int? characteristicId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, decimal>> GetCharacteristicValuesAsync(
        IReadOnlyCollection<int> subdivisionIds,
        int characteristicId,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default);
}
