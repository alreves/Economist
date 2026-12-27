namespace Register.Api.Models;

public sealed class RegisterWorkspaceDto
{
    public IReadOnlyList<RegisterWorkspaceSubdivisionDto> Subdivisions { get; set; } = [];

    public IReadOnlyList<RegisterEntryDto> Entries { get; set; } = [];
}

public sealed class RegisterWorkspaceSubdivisionDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
