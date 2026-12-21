using System.Text.Json;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;

using TaskStatus = YellowDog.Client.Model.TaskStatus;

namespace YellowDog.Client.Tests.Common;

public class EnumDictionaryKeyJsonTests
{
    private static readonly JsonSerializerOptions Options = JsonOptionsFactory.Create();

    [Fact]
    public void SmartEnum_DeserializesAsDictionaryKey()
    {
        string json = """{"UPLOADING":3,"COMPLETED":1}""";

        Dictionary<TaskStatus, int>? statusCounts = JsonSerializer.Deserialize<Dictionary<TaskStatus, int>>(json, Options);

        Assert.Equal(3, statusCounts![TaskStatus.Uploading]);
        Assert.Equal(1, statusCounts[TaskStatus.Completed]);
    }

    [Fact]
    public void SmartEnum_SerializesAsDictionaryKey()
    {
        Dictionary<TaskStatus, int> statusCounts = new() { [TaskStatus.Uploading] = 3 };

        string json = JsonSerializer.Serialize(statusCounts, Options);

        Assert.Equal("""{"UPLOADING":3}""", json);
    }

    [Fact]
    public void SimpleEnum_DeserializesAsDictionaryKey()
    {
        string json = """{"LIST":3}""";

        Dictionary<NodeIdFilter, int>? counts = JsonSerializer.Deserialize<Dictionary<NodeIdFilter, int>>(json, Options);

        Assert.Equal(3, counts![NodeIdFilter.List]);
    }

    [Fact]
    public void SimpleEnum_SerializesAsDictionaryKey()
    {
        Dictionary<NodeIdFilter, int> counts = new() { [NodeIdFilter.List] = 3 };

        string json = JsonSerializer.Serialize(counts, Options);

        Assert.Equal("""{"LIST":3}""", json);
    }
}
