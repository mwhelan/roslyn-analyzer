using ValueOf;

namespace TestAssets.CustomersApi.Domain.Common;

public class Celsius : ValueOf<double, Celsius>
{
    private const double AbsoluteZeroInCelsius = -273.15;

    protected override void Validate()
    {
        if (Value < AbsoluteZeroInCelsius)
        {
            throw new TemperatureBelowAbsoluteZeroException(Value);
        }
    }
}

public class TemperatureBelowAbsoluteZeroException : Exception
{
    public TemperatureBelowAbsoluteZeroException(double degrees)
        : base($"Temperature cannot be below absolute zero. Current value: {degrees}")
    {

    }
}
