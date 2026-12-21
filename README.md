# YellowDog SDK (C#)

The YellowDog SDK allows you to integrate the YellowDog Platform into your .NET applications: manage compute requirements and instances, work requirements and tasks, worker pools, images, namespaces, usage allowances, accounts, and more.

For how the platform works, see the [YellowDog documentation](https://docs.yellowdog.ai).

The SDK is at version 0, a beta for initial trial and development. Its public API isn't yet stable, as it may change
in response to early use. Until version 1.0.0, a new minor version may change the API in ways that need changes to
your code.

## Requirements

- .NET 10 or later
- A YellowDog Platform API key (an `Id`/`Secret` pair). Create an Application in the YellowDog Portal to get one, as
  [Application Access to YellowDog](https://docs.yellowdog.ai/#/the-platform/applications) describes.

## .NET version support

The SDK targets .NET 10, so it runs on .NET 10 and every later version.

- **Tested:** every .NET version that Microsoft supports, as listed in the
  [.NET support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core). Today that is .NET 10 and
  .NET 11. Each new .NET version is added to the tests shortly after its release in November.
- **Supported:** a version that reaches end of life stays supported, but is no longer tested.
- **Minimum version:** raised only in a new major version of the SDK.

## Installation

The SDK is the [`YellowDog.Client`](https://www.nuget.org/packages/YellowDog.Client) package on nuget.org:

```shell
dotnet add package YellowDog.Client
```

## Usage

Connect to the platform with `PlatformClient.Create`, then use whichever client property matches the service you need:

```csharp
using YellowDog.Client;
using YellowDog.Client.Model;

using PlatformClient ydClient = PlatformClient.Create(
        new ServicesSchema(),
        new ApiKey { Id = "...", Secret = "..." },
        new Product("my-app", "1.2.0"));

ComputeRequirement computeRequirement = ydClient.ComputeClient.GetComputeRequirement("some-requirement-id");
```

The products identify your application in the User-Agent header the SDK sends, such as
`yd/1.1.0 yellowdog-sdk-csharp/0.1.0 dotnet/10.0.1 my-app/1.2.0`. They're optional, but recommended. They let
YellowDog see which applications, and which versions of them, use the platform, so YellowDog can support you better.

`ServicesSchema.DefaultUrl` defaults to `https://api.yellowdog.ai` if not set; set it (or an individual `*ServiceUrl` property) explicitly to target a different YellowDog Platform instance:

```csharp
new ServicesSchema { DefaultUrl = "https://portal.yellowdog.co/api" }
```

`PlatformClient` implements `IDisposable` and owns the underlying HTTP connections for every service client it exposes, so wrap it in a `using` statement (or otherwise dispose it) for the lifetime of your application.

### Available clients

| Property | Service |
|---|---|
| `AccountClient` | Users, roles, groups, permissions |
| `ApplicationClient` | Applications |
| `KeyringClient` | Keyrings and credentials |
| `ComputeClient` | Compute requirements, instances, compute sources and templates |
| `ImagesClient` | Machine images, image families and groups |
| `NamespacesClient` | Namespaces |
| `WorkClient` | Work requirements and tasks |
| `WorkerPoolClient` | Worker pools and nodes |
| `AllowancesClient` | Usage allowances |
| `CloudInfoClient` | Cloud provider/region/instance-type/pricing lookups |

### Searching

Methods that search for a collection of results (e.g. `ComputeClient.GetComputeRequirementSummaries(search)`) return a `SearchClient<T>`, which is lazily iterable:

```csharp
ComputeRequirementSummarySearch search = new();
foreach (ComputeRequirementSummary requirement in ydClient.ComputeClient.GetComputeRequirementSummaries(search))
{
    Console.WriteLine(requirement.Name);
}
```

`SearchClient<T>` also offers `.ListAll()` to eagerly load every result into a `List<T>`, and `.Slice(sliceReference)` for manual page-by-page control.

### Retries, timeouts and errors

A failed request is retried up to `ServicesSchema.Retry.MaxAttempts` times, 3 by default, with exponential backoff and full jitter. These are retried: 5xx responses, `429 Too Many Requests`, connection failures and timeouts. Other 4xx responses, including 401 and 403, aren't. A POST isn't retried once the platform may have received it, after a timeout or a dropped connection, as a retry could create the resource twice. To turn retries off, set `Retry = new RetryProperties { MaxAttempts = 0 }` on the `ServicesSchema`.

A request times out after `ServicesSchema.RequestTimeout`, and the TCP connect after `ServicesSchema.ConnectionTimeout`. Both default to 90 seconds. The TLS handshake counts towards `RequestTimeout`, not `ConnectionTimeout`.

An error response throws a `ServiceClientException`, or a subclass of it. A connection failure throws .NET's `HttpRequestException`. So does a connect timeout, with `HttpRequestError.ConnectionError` and a `TimeoutException` as its `InnerException`. A request timeout throws a `TaskCanceledException`, whose `InnerException` is a `TimeoutException`.

### Testing code that uses the SDK

Each client is an interface, such as `IWorkClient`, so your tests can replace it with a mock from a library such as Moq or NSubstitute. Your tests can throw the SDK's exceptions from a mock, as their constructors are public.

A minor release may add members to the client interfaces, as new platform features arrive. Mocking libraries handle this. A class of your own that implements an interface directly may then fail to compile until you add the new members.

## Limitations

The SDK can't yet subscribe to updates to an object, or wait for one to reach a status, as the Java and Python SDKs
can with server-sent events. Fetch the object again to see its changes, such as with
`ComputeClient.GetComputeRequirement`.

## Building from source

The source is on [GitHub](https://github.com/yellowdogai/yellowdog-sdk-csharp). Clone it, then build it and run its
unit tests:

```shell
dotnet build
dotnet test
```

## Licence

The SDK is licensed under the [Apache License 2.0](https://github.com/yellowdogai/yellowdog-sdk-csharp/blob/main/LICENSE).
