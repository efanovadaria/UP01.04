namespace WSUniversalLib;

public class Calculation
{
    public int GetQuantityForOrder(int categoryId, int supplierId, int count, float price, float discount)
    {
        if (count <= 0 || !IsPositiveFinite(price))
        {
            return -1;
        }

        if (!IsFinite(discount) || discount < 0f || discount >= 100f)
        {
            return -1;
        }

        if (!TryGetCategoryCoefficient(categoryId, out decimal categoryCoefficient)
            || !TryGetSupplierLoss(supplierId, out decimal supplierLoss))
        {
            return -1;
        }

        decimal discountedPrice = (decimal)price * (1m - (decimal)discount / 100m);
        decimal volume = count * discountedPrice * categoryCoefficient / (1m - supplierLoss);
        decimal rounded = Math.Ceiling(volume);

        if (rounded > int.MaxValue)
        {
            return -1;
        }

        return (int)rounded;
    }

    private static bool TryGetCategoryCoefficient(int categoryId, out decimal coefficient)
    {
        switch (categoryId)
        {
            case 1:
                coefficient = 2.3m;
                return true;
            case 2:
                coefficient = 4.5m;
                return true;
            default:
                coefficient = 0m;
                return false;
        }
    }

    private static bool TryGetSupplierLoss(int supplierId, out decimal lossRate)
    {
        switch (supplierId)
        {
            case 1:
                lossRate = 0.001m;
                return true;
            case 2:
                lossRate = 0.005m;
                return true;
            default:
                lossRate = 0m;
                return false;
        }
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private static bool IsPositiveFinite(float value)
    {
        return IsFinite(value) && value > 0f;
    }
}
