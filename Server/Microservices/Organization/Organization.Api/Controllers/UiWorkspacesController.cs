using Economist.Documents;
using Microsoft.AspNetCore.Mvc;
using Organization.Api.Models;
using Organization.Api.Services;

namespace Organization.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class UiWorkspacesController : ControllerBase
{
    private readonly ISubdivisionService _subdivisionService;
    private readonly ISubdivisionCharacteristicService _characteristicService;
    private readonly ISubdivisionCharacteristicDocumentService _documentService;
    private readonly ISubdivisionCharacteristicRegisterService _registerService;

    public UiWorkspacesController(
        ISubdivisionService subdivisionService,
        ISubdivisionCharacteristicService characteristicService,
        ISubdivisionCharacteristicDocumentService documentService,
        ISubdivisionCharacteristicRegisterService registerService)
    {
        _subdivisionService = subdivisionService;
        _characteristicService = characteristicService;
        _documentService = documentService;
        _registerService = registerService;
    }

    [HttpGet("subdivision-hierarchy")]
    public async Task<IActionResult> GetSubdivisionHierarchy(
        [FromQuery] int? parentId,
        CancellationToken cancellationToken)
    {
        var children = await _subdivisionService.GetChildrenAsync(parentId, cancellationToken);
        var path = parentId is null
            ? []
            : await _subdivisionService.GetPathAsync(parentId.Value, cancellationToken) ?? [];
        var all = await _subdivisionService.GetAllAsync(cancellationToken);
        return Ok(new { children, path, all });
    }

    [HttpGet("subdivision-characteristics")]
    public async Task<IActionResult> GetSubdivisionCharacteristics(
        [FromQuery] DateOnly? asOfDate,
        [FromQuery] int? subdivisionId,
        [FromQuery] int? characteristicId,
        [FromQuery] bool history = false,
        [FromQuery] DocumentListSortField sortBy = DocumentListSortField.Date,
        [FromQuery] DocumentSortDirection sortDirection = DocumentSortDirection.Descending,
        [FromQuery] RegisterListSortField registerSortBy = RegisterListSortField.Date,
        [FromQuery] DocumentSortDirection registerSortDirection = DocumentSortDirection.Descending,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        CancellationToken cancellationToken = default)
    {
        if (sortBy == DocumentListSortField.Subdivision)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Некорректный запрос",
                detail: "Документы с несколькими подразделениями нельзя сортировать по подразделению.");
        }

        var subdivisions = (await _subdivisionService.GetAllAsync(cancellationToken))
            .Where(x => !x.IsFolder)
            .OrderBy(x => x.Name)
            .ToList();
        var characteristics = await _characteristicService.GetAllAsync(cancellationToken);
        var documents = await _documentService.GetListAsync(
            null,
            null,
            null,
            null,
            sortBy,
            sortDirection,
            cancellationToken: cancellationToken);
        var registerEntries = await _registerService.GetAsync(
            history ? null : asOfDate ?? to ?? DateOnly.FromDateTime(DateTime.UtcNow),
            subdivisionId,
            characteristicId,
            registerSortBy,
            registerSortDirection,
            cancellationToken,
            history ? from : null,
            history ? to : null);
        return Ok(new
        {
            subdivisions,
            characteristics,
            documents,
            registerEntries
        });
    }

    [HttpGet("subdivision-characteristics/documents/form")]
    public async Task<IActionResult> GetSubdivisionCharacteristicDocumentForm(
        [FromQuery] ulong? id,
        [FromQuery] DateOnly? effectiveDate,
        CancellationToken cancellationToken)
    {
        var details = id is null
            ? null
            : await _documentService.GetByIdAsync(id.Value, cancellationToken);
        if (id is not null && details is null)
        {
            return NotFound();
        }

        var subdivisionOptions = (await _subdivisionService.GetAllAsync(cancellationToken))
            .Where(x => !x.IsFolder)
            .OrderBy(x => x.Name)
            .Select(x => new SubdivisionCharacteristicDocumentFormOptionDto
            {
                Id = x.Id,
                Name = x.Name
            })
            .ToList();
        var characteristicOptions = (await _characteristicService.GetAllAsync(cancellationToken))
            .OrderBy(x => x.Name)
            .Select(x => new SubdivisionCharacteristicDocumentFormOptionDto
            {
                Id = x.Id,
                Name = x.Name,
                Unit = x.Unit
            })
            .ToList();
        var lines = details?.Lines
            .OrderBy(x => x.SubdivisionName)
            .ThenBy(x => x.CharacteristicName)
            .Select(x => new SubdivisionCharacteristicDocumentFormLineDto
            {
                Id = x.Id,
                SubdivisionId = x.SubdivisionId,
                SubdivisionName = x.SubdivisionName,
                CharacteristicId = x.CharacteristicId,
                CharacteristicName = x.CharacteristicName,
                Unit = x.Unit,
                Value = x.Value
            })
            .ToList() ?? [];

        if (details is not null)
        {
            foreach (var line in details.Lines)
            {
                EnsureOption(
                    subdivisionOptions,
                    line.SubdivisionId,
                    line.SubdivisionName);
                EnsureOption(
                    characteristicOptions,
                    line.CharacteristicId,
                    line.CharacteristicName,
                    line.Unit);
            }
        }
        else if (subdivisionOptions.FirstOrDefault() is { } subdivision
                 && characteristicOptions.FirstOrDefault() is { } characteristic)
        {
            lines.Add(new SubdivisionCharacteristicDocumentFormLineDto
            {
                SubdivisionId = subdivision.Id,
                SubdivisionName = subdivision.Name,
                CharacteristicId = characteristic.Id,
                CharacteristicName = characteristic.Name,
                Unit = characteristic.Unit,
                Value = 0
            });
        }

        return Ok(new SubdivisionCharacteristicDocumentFormDto
        {
            Id = details?.Id,
            DocumentNumber = details?.DocumentNumber,
            EffectiveDate = details?.EffectiveDate
                ?? effectiveDate
                ?? DateOnly.FromDateTime(DateTime.UtcNow),
            CreatedBy = details?.CreatedBy,
            UpdatedBy = details?.UpdatedBy,
            Lines = lines,
            Subdivisions = subdivisionOptions,
            Characteristics = characteristicOptions
        });
    }

    private static void EnsureOption(
        List<SubdivisionCharacteristicDocumentFormOptionDto> options,
        int id,
        string name,
        string? unit = null)
    {
        if (options.All(x => x.Id != id))
        {
            options.Add(new SubdivisionCharacteristicDocumentFormOptionDto
            {
                Id = id,
                Name = name,
                Unit = unit
            });
        }
    }
}
