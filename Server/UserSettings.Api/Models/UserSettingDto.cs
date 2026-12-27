namespace UserSettings.Api.Models;

public class UserSettingDto
{
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = "null";

    public DateTime UpdatedAt { get; set; }
}
