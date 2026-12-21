using System;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;

namespace YellowDog.Client.Tests.Common;

/// <summary>
/// Reads every concrete type of every polymorphic model through its root, as the server sends it with only its
/// discriminator, and writes it back. A missing or wrong <see cref="JsonDerivedTypeAttribute"/>, or a property the
/// server never sends that fails the read, shows up here.
/// </summary>
public class PolymorphicRoundTripTests
{
    private static readonly JsonSerializerOptions Options = JsonOptionsFactory.Create();

    public static TheoryData<Type, Type, string> DerivedTypes()
    {
        TheoryData<Type, Type, string> data = new();
        foreach (Type root in typeof(Keyring).Assembly.GetTypes())
        {
            JsonPolymorphicAttribute? polymorphic = root.GetCustomAttribute<JsonPolymorphicAttribute>(inherit: false);
            if (polymorphic == null)
            {
                continue;
            }

            foreach (JsonDerivedTypeAttribute derived in root.GetCustomAttributes<JsonDerivedTypeAttribute>(false))
            {
                data.Add(root, derived.DerivedType, (string)derived.TypeDiscriminator!);
            }
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(DerivedTypes))]
    public void DerivedType_RoundTripsThroughItsRoot(Type root, Type derivedType, string discriminator)
    {
        // given
        string propertyName = root.GetCustomAttribute<JsonPolymorphicAttribute>()!.TypeDiscriminatorPropertyName
                ?? "$type";
        string json = $$"""{"{{propertyName}}":"{{discriminator}}"}""";

        // when
        object read = JsonSerializer.Deserialize(json, root, Options)!;
        string written = JsonSerializer.Serialize(read, root, Options);

        // then
        Assert.IsType(derivedType, read);
        Assert.Contains($"\"{propertyName}\":\"{discriminator}\"", written, StringComparison.Ordinal);
        Assert.IsType(derivedType, JsonSerializer.Deserialize(written, root, Options));
    }
}
