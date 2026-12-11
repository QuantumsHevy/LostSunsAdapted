using HighPowerReactors;
using Xunit;
public class ReactorMathTests
{
    [Theory]
    [InlineData(5.0, "5")]
    [InlineData(1600.0, "1600")]
    [InlineData(0.25, "0.25")]
    public void Plain_numbers_have_no_separators(double value, string expected)
        => Assert.Equal(expected, ReactorMath.FormatNumber(value));
    [Theory]
    [InlineData(500.0, "500 kW")]
    [InlineData(8250.0, "8250 kW")]
    [InlineData(11000.0, "11000 kW")]
    [InlineData(0.5, "0.5 kW")]
    public void Power_always_stays_in_kilowatts(double kilowatts, string expected)
        => Assert.Equal(expected, ReactorMath.FormatKilowatts(kilowatts));
    [Theory]
    [InlineData(3.0E-06, "0.00000")]
    [InlineData(1.2E-05, "0.00001")]
    [InlineData(0.5, "0.50000")]
    [InlineData(2.0, "2.00000")]
    public void Rates_use_five_decimal_places(double perSecond, string expected)
        => Assert.Equal(expected, ReactorMath.FormatRate(perSecond));
    [Theory]
    [InlineData(8000.0, "8000 EC")]
    [InlineData(9000000.0, "9 MEC")]
    public void Charge_scales_only_from_a_million(double ec, string expected)
        => Assert.Equal(expected, ReactorMath.FormatScaled(ec, "EC", 1e6));
}