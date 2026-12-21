using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Reflection;

using YellowDog.Client.Model;

namespace YellowDog.Client.Tests;

public class ClientNullArgumentTests
{
    private static readonly NullabilityInfoContext Nullability = new();

    [Fact]
    public void EveryClientMethod_WithNullForANonNullableArgument_ThrowsArgumentNullException()
    {
        // given
        using PlatformClient platformClient = CreateClientThatCannotConnect();
        List<(object Client, MethodInfo Method, int NullIndex)> calls = NullArgumentCalls(platformClient).ToList();
        List<string> failures = [];

        // when
        foreach ((object client, MethodInfo method, int nullIndex) in calls)
        {
            Exception? thrown = Invoke(client, method, nullIndex);
            if (thrown is not ArgumentNullException exception
                || exception.ParamName != method.GetParameters()[nullIndex].Name)
            {
                failures.Add($"{method.DeclaringType!.Name}.{method.Name}({method.GetParameters()[nullIndex].Name}): "
                        + $"{thrown?.GetType().Name ?? "nothing"} thrown");
            }
        }

        // then
        Assert.NotEmpty(calls);
        Assert.Empty(failures);
    }

    [Fact]
    public void AddNodeActions_WithEveryArgument_GetsPastTheChecksToTheConnection()
    {
        // given
        using PlatformClient platformClient = CreateClientThatCannotConnect();
        List<NodeActionGroup> actionGroups = [new() { Actions = [new NodeRunCommandAction { Path = "echo" }] }];

        // when
        Exception? thrown = Record.Exception(
                () => platformClient.WorkerPoolClient.AddNodeActions("ydid:wrkrpool:000000:abc", actionGroups));

        // then
        Assert.IsType<HttpRequestException>(thrown);
    }

    // A missing guard then fails fast with a connection error, not a request to the platform.
    private static PlatformClient CreateClientThatCannotConnect() =>
            PlatformClient.Create(
                    new ServicesSchema
                    {
                        DefaultUrl = "http://127.0.0.1:1",
                        Retry = new RetryProperties { MaxAttempts = 0 },
                    },
                    new ApiKey { Id = "key-id", Secret = "key-secret" });

    private static IEnumerable<(object Client, MethodInfo Method, int NullIndex)> NullArgumentCalls(
            PlatformClient platformClient)
    {
        foreach (PropertyInfo property in typeof(PlatformClient).GetProperties())
        {
            object client = property.GetValue(platformClient)!;
            InterfaceMapping mapping = client.GetType().GetInterfaceMap(property.PropertyType);
            for (int m = 0; m < mapping.InterfaceMethods.Length; m++)
            {
                MethodInfo method = mapping.InterfaceMethods[m];
                MethodInfo closed = method.IsGenericMethodDefinition
                        ? method.MakeGenericMethod(method.GetGenericArguments().Select(ConcreteTypeFor).ToArray())
                        : method;
                // The implementation's parameters, as one may accept null where the generated interface doesn't say.
                ParameterInfo[] parameters = mapping.TargetMethods[m].GetParameters();
                for (int i = 0; i < parameters.Length; i++)
                {
                    if (IsNonNullableReference(parameters[i]))
                    {
                        yield return (client, closed, i);
                    }
                }
            }
        }
    }

    private static bool IsNonNullableReference(ParameterInfo parameter)
    {
        if (parameter.ParameterType.IsGenericParameter)
        {
            return parameter.ParameterType.GetGenericParameterConstraints().Any(type => type.IsInterface);
        }
        return !parameter.ParameterType.IsValueType
               && Nullability.Create(parameter).WriteState == NullabilityState.NotNull;
    }

    private static Exception? Invoke(object client, MethodInfo method, int nullIndex)
    {
        object?[] arguments = method.GetParameters()
                .Select((parameter, i) => i == nullIndex ? null : ArgumentFor(parameter.ParameterType))
                .ToArray();
        try
        {
            method.Invoke(client, arguments);
            return null;
        }
        catch (TargetInvocationException e)
        {
            return e.InnerException;
        }
    }

    private static object ArgumentFor(Type type)
    {
        if (type == typeof(string))
        {
            return "value";
        }
        if (type == typeof(Type))
        {
            return typeof(object);
        }
        if (type.IsArray)
        {
            return Array.CreateInstance(type.GetElementType()!, 0);
        }
        return Activator.CreateInstance(ConcreteTypeFor(type))!;
    }

    private static Type ConcreteTypeFor(Type type)
    {
        Type target = type.IsGenericParameter ? type.GetGenericParameterConstraints().Single() : type;
        if (!target.IsInterface && !target.IsAbstract)
        {
            return target;
        }
        return typeof(PlatformClient).Assembly.GetTypes()
                .First(candidate => !candidate.IsAbstract && !candidate.IsInterface && target.IsAssignableFrom(candidate));
    }
}
