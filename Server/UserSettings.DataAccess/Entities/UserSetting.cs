namespace UserSettings.DataAccess.Entities;

public class UserSetting
{
    public string UserId { get; set; } = string.Empty;

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = "null";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
