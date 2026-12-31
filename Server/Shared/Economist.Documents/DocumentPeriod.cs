namespace Economist.Documents;

public static class DocumentPeriod
{
    public static void EnsureValidMonth(int year, int month)
    {
        if (year is < 2000 or > 2100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(year),
                "Год должен быть в диапазоне от 2000 до 2100.");
        }

        if (month is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(
                nameof(month),
                "Месяц должен быть в диапазоне от 1 до 12.");
        }
    }
}
