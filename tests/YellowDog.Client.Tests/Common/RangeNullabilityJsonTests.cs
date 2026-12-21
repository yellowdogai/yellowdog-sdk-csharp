using System.Text.Json;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;

namespace YellowDog.Client.Tests.Common;

public class RangeNullabilityJsonTests
{
    private static readonly JsonSerializerOptions Options = JsonOptionsFactory.Create();

    [Fact]
    public void DoubleRange_DeserializesMissingMax_AsNull()
    {
        string json = """{"min":1.5}""";

        DoubleRange? range = JsonSerializer.Deserialize<DoubleRange>(json, Options);

        Assert.Equal(1.5, range!.Min);
        Assert.Null(range.Max);
    }

    [Fact]
    public void DoubleRange_SerializesNullMax_LeavingItOut()
    {
        DoubleRange range = new() { Min = 1.5, Max = null };

        string json = JsonSerializer.Serialize(range, Options);

        Assert.Equal("{\"min\":1.5}", json);
    }

    [Fact]
    public void StringAttributeValue_DeserializesMissingValue_AsNull()
    {
        string json = """{"attribute":"region"}""";

        StringAttributeValue? value = JsonSerializer.Deserialize<StringAttributeValue>(json, Options);

        Assert.Equal("region", value!.Attribute);
        Assert.Null(value.Value);
    }
}
