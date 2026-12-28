namespace ServiceCostCalculations.Api.Clients;

public sealed record ActualServiceQuantityTotal(
    int SourceSubdivisionId,
    string SourceSubdivisionName,
    int ProvidedServiceId,
    string ProvidedServiceName,
    int RecipientSubdivisionId,
    string RecipientSubdivisionName,
    decimal Quantity);

public interface IActualServiceQuantityClient
{
    Task<IReadOnlyList<ActualServiceQuantityTotal>> GetMonthTotalsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
