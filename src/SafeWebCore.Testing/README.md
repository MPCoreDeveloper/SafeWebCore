# SafeWebCore.Testing

Consumer-facing testing helpers for SafeWebCore.

**Current version:** 1.0.0-preview.8

## Features

- Assert common security headers are present with expected values
- Assert a specific header value (`AssertHeaderValue`) and that a header is absent (`AssertHasNoHeader`)
- Assert individual CSP directives (`AssertCspDirective`, `AssertHasNoCspDirective`) with exact values
- Assert CSP mode (enforce vs report-only)
- Assert nonce presence and consistency
- Bootstrap helpers for `WebApplicationFactory` and `TestServer`

## Example usage

```csharp
using SafeWebCore.Testing;
using Xunit;

public class SecurityHeadersTests : IClassFixture<MyWebAppFactory>
{
    private readonly HttpClient _client;

    public SecurityHeadersTests(MyWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ReturnsExpectedSecurityHeaders()
    {
        var response = await _client.GetAsync("/");

        response.AssertHasSecurityHeaders();
        response.AssertHasCspEnforceMode();
        response.AssertHasNonceInCsp();
    }
}
```

## Compatibility

This package is additive and does not affect runtime behavior.
