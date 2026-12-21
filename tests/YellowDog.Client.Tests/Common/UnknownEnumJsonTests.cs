using System.Text.Json;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;

using TaskStatus = YellowDog.Client.Model.TaskStatus;

namespace YellowDog.Client.Tests.Common;

public class UnknownEnumJsonTests
{
    private static readonly JsonSerializerOptions Options = JsonOptionsFactory.Create();

    [Fact]
    public void Enum_KnownValue_DeserializesToItsMember()
    {
        // when
        NodeIdFilter filter = JsonSerializer.Deserialize<NodeIdFilter>("\"LIST\"", Options);

        // then
        Assert.Equal(NodeIdFilter.List, filter);
        Assert.False(filter.IsUnknown);
    }

    [Fact]
    public void Enum_UnknownValue_DeserializesAndWritesBackAsReceived()
    {
        // given
        string json = "\"ADDED_LATER\"";

        // when
        NodeIdFilter filter = JsonSerializer.Deserialize<NodeIdFilter>(json, Options);

        // then
        Assert.True(filter.IsUnknown);
        Assert.Equal("ADDED_LATER", filter.ToString());
        Assert.Equal(json, JsonSerializer.Serialize(filter, Options));
    }

    [Fact]
    public void Enum_NullableProperty_ReadsNullAndUnknownValues()
    {
        // given
        string json = """[{"path":"/bin/a","nodeIdFilter":null},{"path":"/bin/b","nodeIdFilter":"ADDED_LATER"}]""";

        // when
        List<NodeRunCommandAction> actions = JsonSerializer.Deserialize<List<NodeRunCommandAction>>(json, Options)!;

        // then
        Assert.Null(actions[0].NodeIdFilter);
        Assert.True(actions[1].NodeIdFilter!.Value.IsUnknown);
    }

    [Fact]
    public void Enum_ImplicitConversionFromString_EqualsTheKnownMember()
    {
        // when
        NodeIdFilter filter = "LIST";

        // then
        Assert.True(filter == NodeIdFilter.List);
        Assert.Equal(NodeIdFilter.List.GetHashCode(), filter.GetHashCode());
    }

    [Fact]
    public void Enum_Default_IsUnknown()
    {
        // when
        NodeIdFilter filter = default;

        // then
        Assert.True(filter.IsUnknown);
        Assert.NotEqual(NodeIdFilter.List, filter);
    }

    [Fact]
    public void SmartEnum_KnownValue_HasItsFields()
    {
        // when
        TaskStatus status = JsonSerializer.Deserialize<TaskStatus>("\"COMPLETED\"", Options);

        // then
        Assert.Equal(TaskStatus.Completed, status);
        Assert.False(status.IsUnknown);
        Assert.True(status.Finished);
        Assert.False(status.Waiting);
    }

    [Fact]
    public void SmartEnum_UnknownValue_HasNullFieldsAndWritesBackAsReceived()
    {
        // given
        string json = "\"ADDED_LATER\"";

        // when
        TaskStatus status = JsonSerializer.Deserialize<TaskStatus>(json, Options);

        // then
        Assert.True(status.IsUnknown);
        Assert.Null(status.Finished);
        Assert.Null(status.Waiting);
        Assert.Equal(json, JsonSerializer.Serialize(status, Options));
    }

    [Fact]
    public void SmartEnum_UnknownValue_DeserializesAsDictionaryKey()
    {
        // given
        string json = """{"ADDED_LATER":2}""";

        // when
        Dictionary<TaskStatus, int> counts = JsonSerializer.Deserialize<Dictionary<TaskStatus, int>>(json, Options)!;

        // then
        Assert.Equal(2, counts[new TaskStatus("ADDED_LATER")]);
        Assert.Equal(json, JsonSerializer.Serialize(counts, Options));
    }

    [Fact]
    public void Enum_Default_WritesNullAndHasAnEmptyString()
    {
        // given
        NodeIdFilter filter = default;

        // when
        string json = JsonSerializer.Serialize(filter, Options);

        // then
        Assert.Equal("null", json);
        Assert.Equal(string.Empty, filter.ToString());
    }

    [Fact]
    public void Enum_Null_ReadsAsDefault()
    {
        // given
        const string json = "null";

        // when
        NodeIdFilter filter = JsonSerializer.Deserialize<NodeIdFilter>(json, Options);

        // then
        Assert.Equal(default, filter);
    }

    [Fact]
    public void Enum_Default_FailsToWriteAsDictionaryKey()
    {
        // given
        Dictionary<NodeIdFilter, int> counts = new() { [default] = 1 };

        // when
        Action write = () => JsonSerializer.Serialize(counts, Options);

        // then
        Assert.Throws<JsonException>(write);
    }

    [Fact]
    public void SmartEnum_KnownValueIncludingNothing_HasEmptyIncludes()
    {
        // when
        IReadOnlySet<Permission>? includes = Permission.NamespaceRead.Includes;

        // then
        Assert.NotNull(includes);
        Assert.Empty(includes);
    }
}
