using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;

namespace YellowDog.Client.Common.Web;

/// <summary>
/// Identifies this SDK, the runtime it's hosted on and the application to YellowDog Platform via the standard
/// User-Agent header, such as <c>yd/1.1.0 yellowdog-sdk-csharp/0.1.0 dotnet/10.0.1 my-app/1.2.0</c>.
/// </summary>
internal sealed class UserAgent
{
    // The User-Agent format version, which every YellowDog SDK sends first.
    private static readonly ProductInfoHeaderValue FormatProduct = new("yd", "1.1.0");

    private readonly List<ProductInfoHeaderValue> products;

    public UserAgent(Product sdk, params Product[] applicationProducts)
    {
        products =
        [
            FormatProduct,
            ToHeaderValue(sdk),
            ToHeaderValue(new Product("dotnet", Environment.Version.ToString())),
            .. applicationProducts.Select(ToHeaderValue),
        ];
    }

    public static UserAgent ForThisSdk(params Product[] applicationProducts)
    {
        string? informationalVersion = typeof(UserAgent).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        // The build appends "+" and the commit, which the platform doesn't need.
        string version = informationalVersion?.Split('+')[0] ?? "unknown";
        return new UserAgent(new Product("yellowdog-sdk-csharp", version), applicationProducts);
    }

    public void AddHeader(HttpRequestMessage request)
    {
        foreach (ProductInfoHeaderValue product in products)
        {
            request.Headers.UserAgent.Add(product);
        }
    }

    private static ProductInfoHeaderValue ToHeaderValue(Product product)
    {
        return new ProductInfoHeaderValue(product.Name, product.Version);
    }
}
