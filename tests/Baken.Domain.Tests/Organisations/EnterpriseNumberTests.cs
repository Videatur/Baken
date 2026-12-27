using Baken.Domain.Common;
using Baken.Domain.Organisations;

namespace Baken.Domain.Tests.Organisations;

public class EnterpriseNumberTests
{
    [Theory]
    [InlineData("0403.170.701")]
    [InlineData("0403170701")]
    [InlineData("BE 0403 170 701")]
    public void Common_notations_are_normalised(string input) =>
        EnterpriseNumber.Parse(input).ShouldBe("0403.170.701");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0403.170.702")]
    [InlineData("2403.170.701")]
    [InlineData("403170701")]
    [InlineData("04031707O1")]
    public void Invalid_numbers_are_refused(string? input) =>
        Should.Throw<DomainException>(() => EnterpriseNumber.Parse(input));
}
