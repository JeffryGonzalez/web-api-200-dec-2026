# What goes on the wire

Decide what your JSON looks like, and what you'll accept: a custom converter, unknown fields, and a name of your own.

> **Builds on the demo.** You need `/licenses`, with enums sent as strings. If you followed along, skip the first step.

## Catch up, if you didn't follow along

Do this only if `Software.Api/Licenses/LicenseEndpoints.cs` doesn't exist yet.

<details>
<summary>Create Software.Api/Licenses/LicenseEndpoints.cs</summary>

```csharp
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Software.Api.Licenses;

public enum LicenseType { PerSeat, Site, OpenSource }

public record SoftwareVersion(int Major, int Minor, int Patch);

public record License
{
    [Required]
    public string Product { get; init; } = string.Empty;
    public LicenseType Type { get; init; }
    public SoftwareVersion? Version { get; init; }
    public DateOnly Expires { get; init; }
    [Range(1, 100)]
    public int Seats { get; init; } = 1;
}

// Just enough to look at what goes on the wire: a hard-coded sample and no database.
public static class LicenseEndpoints
{
    private static readonly License Sample = new()
    {
        Product = "Rider",
        Type = LicenseType.PerSeat,
        Version = new SoftwareVersion(2026, 1, 3),
        Expires = new DateOnly(2027, 1, 1),
        Seats = 12
    };

    public static IEndpointRouteBuilder MapLicenseEndpoints(this IEndpointRouteBuilder app)
    {
        var licenses = app.MapGroup("/licenses");

        licenses.MapGet("", GetLicense);
        licenses.MapPost("", AddLicense);

        return app;
    }

    private static Ok<License> GetLicense()
    {
        return TypedResults.Ok(Sample);
    }

    // It doesn't save anything. It sends back what it understood.
    private static Ok<License> AddLicense(License request)
    {
        return TypedResults.Ok(request);
    }
}
```

</details>

<details>
<summary>Change Software.Api/Program.cs</summary>

Add these at the top:

```csharp
using System.Text.Json.Serialization;
using Software.Api.Licenses;
```

Add this after `builder.Services.AddControllers();`, leaving out `AddValidation` if you already have it:

```csharp
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
```

Add this after `app.MapControllers();`:

```csharp
app.MapLicenseEndpoints();
```

</details>

## Try it

Add these to `Software.Api/Software.Api.http`, start the `AppHost`, and send the first one.

```http
GET {{Software.Api_HostAddress}}/licenses

###

POST {{Software.Api_HostAddress}}/licenses
Content-Type: application/json

{
  "product": "Rider",
  "type": "Site",
  "version": "2026.1.3",
  "expires": "2027-01-01"
}

###

# Spot the typo
POST {{Software.Api_HostAddress}}/licenses
Content-Type: application/json

{
  "product": "Rider",
  "tpye": "Site"
}

###

POST {{Software.Api_HostAddress}}/licenses
Content-Type: application/json

{
  "product": "Rider",
  "seats": 0
}

###

GET {{Software.Api_HostAddress}}/openapi/v1.json

###
```

`version` is an object with three numbers. The `POST` sends a string, and gets a 400. People write a version as `2026.1.3`.

## Write a converter

<details>
<summary>Create Software.Api/Licenses/SoftwareVersionConverter.cs</summary>

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Software.Api.Licenses;

// On the wire a version is "2026.1.3", not an object with three numbers.
public class SoftwareVersionConverter : JsonConverter<SoftwareVersion>
{
    public override SoftwareVersion Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var parts = reader.GetString()?.Split('.') ?? [];
        if (parts.Length == 3
            && int.TryParse(parts[0], out var major)
            && int.TryParse(parts[1], out var minor)
            && int.TryParse(parts[2], out var patch))
        {
            return new SoftwareVersion(major, minor, patch);
        }

        throw new JsonException("A version looks like 2026.1.3.");
    }

    public override void Write(Utf8JsonWriter writer, SoftwareVersion value, JsonSerializerOptions options)
    {
        writer.WriteStringValue($"{value.Major}.{value.Minor}.{value.Patch}");
    }
}
```

</details>

Put it on the type, so it goes wherever the type goes. That includes controllers, whose JSON options are separate.

<details>
<summary>Change Software.Api/Licenses/LicenseEndpoints.cs</summary>

Add this at the top:

```csharp
using System.Text.Json.Serialization;
```

Add this directly above `public record SoftwareVersion`:

```csharp
[JsonConverter(typeof(SoftwareVersionConverter))]
```

</details>

Restart. Send the `GET` and the first `POST`. Then send the `POST` again with `"version": "abc"`.

## What does the spec say now?

Send the OpenAPI request and find `SoftwareVersion` under `schemas`.

<details>
<summary>What you should see</summary>

```json
"SoftwareVersion": { }
```

An empty schema allows anything. Before your converter, the spec was right. Now it says nothing. The generator can't see inside a converter.

</details>

## Reject what you don't recognize

Send the `POST` with the typo. Decide first what you think comes back.

<details>
<summary>What you should see</summary>

A 200. `tpye` was ignored, so `type` is `PerSeat`, the default, and nothing told the caller.

</details>

Make unknown fields an error.

<details>
<summary>Change Software.Api/Program.cs</summary>

Replace your `ConfigureHttpJsonOptions` with this:

```csharp
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow; // A typo is a 400.
});
```

</details>

Restart and send it again. Then look for `License` in the spec. It changed, and you didn't touch it.

Is this right for every API? What happens to your callers when one of them sends a field you don't have yet?

## A name of your own

Sometimes the name on the wire isn't up to you. Call `Seats` `seat_count`.

<details>
<summary>Change Software.Api/Licenses/LicenseEndpoints.cs</summary>

Replace `[Range(1, 100)]` with this:

```csharp
[JsonPropertyName("seat_count"), Range(1, 100)]
```

</details>

Restart and send the last `POST`, then change `seats` to `seat_count` and send it again. Read the second error closely.

<details>
<summary>What you should see</summary>

`seats` is now an unknown field, so that's a 400 from reading the JSON. `seat_count` gets a 400 from validation, and it's about `Seats`:

```json
"errors": { "Seats": ["The field Seats must be between 1 and 100."] }
```

You sent `seat_count`. The error names your C# property.

</details>

## Optional: test the converter

A converter has right and wrong answers, so this is a unit test, with no host and no Docker.

<details>
<summary>One way to do it</summary>

Create `Software.Tests/Licenses/SoftwareVersions.cs`:

```csharp
using System.Text.Json;
using Software.Api.Licenses;

namespace Software.Tests.Licenses;

// A unit test: no host and no database. A converter is just a thing with right and wrong answers.
public class SoftwareVersions
{
    [Fact]
    public void WritesAString()
    {
        Assert.Equal("\"2026.1.3\"", JsonSerializer.Serialize(new SoftwareVersion(2026, 1, 3)));
    }

    [Fact]
    public void ReadsAString()
    {
        Assert.Equal(new SoftwareVersion(2026, 1, 3), JsonSerializer.Deserialize<SoftwareVersion>("\"2026.1.3\""));
    }

    [Theory]
    [InlineData("\"2026.1\"")]
    [InlineData("\"not.a.version\"")]
    public void RejectsAnythingElse(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SoftwareVersion>(json));
    }
}
```

</details>

## What you used

- `ConfigureHttpJsonOptions`
- `JsonStringEnumConverter`
- `JsonConverter<T>`, and `[JsonConverter]` on a type
- `JsonUnmappedMemberHandling.Disallow`
- `[JsonPropertyName]`

## Optional: ask your AI

If you have an assistant handy, try these. None of them are required.

- Ask how to make validation errors use the name on the wire instead of the C# property. Then try what it says. Did it work?
- Before you ask, write down what you think happens to your existing callers if you turn on `Disallow` today. Then ask, and compare.
