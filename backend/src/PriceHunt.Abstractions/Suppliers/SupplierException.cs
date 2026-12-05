namespace PriceHunt.Abstractions.Suppliers;

public class SupplierException : Exception
{
    public SupplierException(string supplierCode, string message) : base(message)
    {
        SupplierCode = supplierCode;
    }

    public string SupplierCode { get; }
}
