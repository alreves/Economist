using ServiceCostCalculations.DataAccess.Entities;

namespace ServiceCostCalculations.Api.Services;

public static class ServiceCostCalculationStatusCatalog
{
    public static string GetName(ServiceCostCalculationStatus status) => status switch
    {
        ServiceCostCalculationStatus.New => "Новый",
        ServiceCostCalculationStatus.InProgress => "В обработке",
        ServiceCostCalculationStatus.Processed => "Обработан",
        _ => throw new ArgumentException("Статус документа указан неверно.", nameof(status))
    };
}
