using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Claims;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace PiiMaskingFunction.Tests.Helpers;

/// <summary>
/// Concrete implementation of HttpRequestData used for unit testing.
/// </summary>
internal sealed class TestHttpRequestData : HttpRequestData
{
    private readonly Stream _body;

    public TestHttpRequestData(FunctionContext context, string body)
        : base(context)
    {
        _body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(body));
    }

    public override Stream Body => _body;

    public override HttpHeadersCollection Headers { get; } = new HttpHeadersCollection();

    public override IReadOnlyCollection<IHttpCookie> Cookies { get; } =
        Array.Empty<IHttpCookie>();

    public override Uri Url { get; } = new Uri("http://localhost/api/pii-mask");

    public override IEnumerable<ClaimsIdentity> Identities { get; } =
        Array.Empty<ClaimsIdentity>();

    public override string Method { get; } = "POST";

    public override HttpResponseData CreateResponse()
    {
        return new TestHttpResponseData(FunctionContext);
    }
}

internal sealed class TestHttpResponseData : HttpResponseData
{
    public TestHttpResponseData(FunctionContext context) : base(context)
    {
        Body = new MemoryStream();
    }

    public override HttpStatusCode StatusCode { get; set; }

    public override HttpHeadersCollection Headers { get; set; } = new HttpHeadersCollection();

    public override Stream Body { get; set; }

    public override HttpCookies Cookies { get; } = new TestHttpCookies();
}

internal sealed class TestHttpCookies : HttpCookies
{
    private readonly List<IHttpCookie> _cookies = new();
    public override void Append(string name, string value) =>
        _cookies.Add(new TestHttpCookie(name, value));
    public override void Append(IHttpCookie cookie) => _cookies.Add(cookie);
    public override IHttpCookie CreateNew() => new TestHttpCookie(string.Empty, string.Empty);
}

internal sealed class TestHttpCookie : IHttpCookie
{
    public TestHttpCookie(string name, string value)
    {
        Name = name;
        Value = value;
    }
    public string Name { get; set; }
    public string Value { get; set; }
    public string? Domain { get; set; }
    public DateTimeOffset? Expires { get; set; }
    public bool? HttpOnly { get; set; }
    public double? MaxAge { get; set; }
    public string? Path { get; set; }
    public SameSite SameSite { get; set; }
    public bool? Secure { get; set; }
}
