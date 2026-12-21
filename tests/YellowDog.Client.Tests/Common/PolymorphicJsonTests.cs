using System.Text.Json;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;

namespace YellowDog.Client.Tests.Common;

public class PolymorphicJsonTests
{
    private static readonly JsonSerializerOptions Options = JsonOptionsFactory.Create();

    [Fact]
    public void User_RoundTripsThroughDeclaredInterfaceType_PreservingConcreteType()
    {
        User original = new InternalUser { Id = "user-1", Name = "Alice", Username = "alice" };

        string json = JsonSerializer.Serialize(original, Options);
        User roundTripped = JsonSerializer.Deserialize<User>(json, Options)!;

        Assert.IsType<InternalUser>(roundTripped);
        Assert.Equal("user-1", roundTripped.Id);
        Assert.Equal("alice", ((InternalUser)roundTripped).Username);
    }

    [Fact]
    public void User_SerializesWithTypeDiscriminator()
    {
        User original = new InternalUser { Id = "user-1", Name = "Alice", Username = "alice" };

        string json = JsonSerializer.Serialize(original, Options);

        Assert.Contains("\"type\":\"co.yellowdog.platform.model.InternalUser\"", json);
    }

    [Fact]
    public void NodeAction_RoundTripsThroughInterfaceCollection()
    {
        List<INodeAction> actions = [new NodeRunCommandAction { Path = "/bin/echo", NodeIdFilter = NodeIdFilter.List }];

        string json = JsonSerializer.Serialize(actions, Options);
        List<INodeAction>? roundTripped = JsonSerializer.Deserialize<List<INodeAction>>(json, Options);

        INodeAction action = Assert.Single(roundTripped!);
        NodeRunCommandAction runCommand = Assert.IsType<NodeRunCommandAction>(action);
        Assert.Equal("/bin/echo", runCommand.Path);
        Assert.Equal(NodeIdFilter.List, runCommand.NodeIdFilter);
    }

    [Fact]
    public void ComputeSource_ReadsGceSourceWithoutAliasedProperties_ComputingThemFromItsOwn()
    {
        // given
        const string json = """
            {
              "type": "co.yellowdog.platform.model.GceInstancesComputeSource",
              "name": "gce",
              "credential": "keyring/gce",
              "project": "project",
              "region": "europe-west2",
              "zone": "europe-west2-a",
              "machineType": "n2-standard-4",
              "image": "projects/debian-cloud/global/images/debian-12"
            }
            """;

        // when
        IComputeSource source = JsonSerializer.Deserialize<IComputeSource>(json, Options)!;

        // then
        Assert.Equal("n2-standard-4", source.InstanceType);
        Assert.Equal("projects/debian-cloud/global/images/debian-12", source.ImageId);
        Assert.Equal("europe-west2-a", source.Subregion);
    }

    [Fact]
    public void ComputeSource_WritesGceSourceWithoutAliasedProperties()
    {
        // given
        IComputeSource source = new GceInstancesComputeSource
        {
            Name = "gce",
            Credential = "keyring/gce",
            Project = "project",
            Region = "europe-west2",
            Zone = "europe-west2-a",
            MachineType = "n2-standard-4",
            Image = "projects/debian-cloud/global/images/debian-12",
        };

        // when
        string json = JsonSerializer.Serialize(source, Options);

        // then
        Assert.DoesNotContain("instanceType", json);
        Assert.DoesNotContain("imageId", json);
        Assert.DoesNotContain("subregion", json);
    }

    [Fact]
    public void ComputeSourceTemplate_ReadsAttributesOfEachValueType_ThroughTheirNonGenericRoot()
    {
        // given
        const string json = """
            {
              "source": {"type": "co.yellowdog.platform.model.SimulatorComputeSource", "name": "simulator"},
              "attributes": [
                {"type": "co.yellowdog.platform.model.NumericAttributeValue", "attribute": "cores", "value": 4},
                {"type": "co.yellowdog.platform.model.StringAttributeValue", "attribute": "os", "value": "linux"}
              ]
            }
            """;

        // when
        ComputeSourceTemplate template = JsonSerializer.Deserialize<ComputeSourceTemplate>(json, Options)!;

        // then
        Assert.Collection(
            template.Attributes!,
            cores => Assert.Equal(4.0, Assert.IsType<NumericAttributeValue>(cores).Value),
            os => Assert.Equal("linux", os.Value));
    }

    [Fact]
    public void AttributeValue_WritesItsValueOnce()
    {
        // given
        IAttributeValue attribute = new NumericAttributeValue { Attribute = "cores", Value = 4 };

        // when
        string json = JsonSerializer.Serialize(attribute, Options);

        // then
        Assert.Equal(
            """{"type":"co.yellowdog.platform.model.NumericAttributeValue","attribute":"cores","value":4}""",
            json);
    }

    [Fact]
    public void Enum_SerializesUsingWireValue_NotMemberName()
    {
        string json = JsonSerializer.Serialize(NodeIdFilter.List, Options);

        Assert.Equal("\"LIST\"", json);
    }

    [Fact]
    public void Enum_RoundTripsAsDictionaryKey()
    {
        string json = JsonSerializer.Serialize(new Dictionary<NodeIdFilter, int> { [NodeIdFilter.List] = 1 }, Options);

        Assert.Equal("{\"LIST\":1}", json);
        Assert.Equal(1, JsonSerializer.Deserialize<Dictionary<NodeIdFilter, int>>(json, Options)![NodeIdFilter.List]);
    }

    [Fact]
    public void WorkerPool_ReadsProvisionedPoolWithProperties_AsItsOwnPropertiesType()
    {
        // given
        const string json = """
            {
              "type": "co.yellowdog.platform.model.ProvisionedWorkerPool",
              "name": "pool",
              "properties": { "workerTag": "tag", "maxNodes": 2 }
            }
            """;

        // when
        IWorkerPool pool = JsonSerializer.Deserialize<IWorkerPool>(json, Options)!;

        // then
        ProvisionedWorkerPool provisioned = Assert.IsType<ProvisionedWorkerPool>(pool);
        Assert.Equal(2, provisioned.Properties!.MaxNodes);
        Assert.Equal("tag", pool.Properties!.WorkerTag);
    }

    [Fact]
    public void WorkerPool_ReadsConfiguredPoolWithProperties_AsItsOwnPropertiesType()
    {
        // given
        const string json = """
            {
              "type": "co.yellowdog.platform.model.ConfiguredWorkerPool",
              "name": "pool",
              "properties": { "workerTag": "tag", "targetNodeCount": 3 }
            }
            """;

        // when
        IWorkerPool pool = JsonSerializer.Deserialize<IWorkerPool>(json, Options)!;

        // then
        ConfiguredWorkerPool configured = Assert.IsType<ConfiguredWorkerPool>(pool);
        Assert.Equal(3, configured.Properties!.TargetNodeCount);
        Assert.Equal("tag", pool.Properties!.WorkerTag);
    }
}
