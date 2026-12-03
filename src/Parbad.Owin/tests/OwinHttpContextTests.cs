using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using NUnit.Framework;
using Parbad.Builder;
using Parbad.Internal;

namespace Parbad.Owin.Tests;

/// <summary>
/// ASP.NET MVC 5 and WebForms applications reach Parbad through OWIN (UseOwin, UseOwinFromCurrentHttpContext).
/// </summary>
[TestFixture]
public class OwinHttpContextTests
{
    private OwinContext _owinContext = null!;
    private ServiceProvider _services = null!;

    [SetUp]
    public void Setup()
    {
        _owinContext = new OwinContext();
        _owinContext.Response.Body = new MemoryStream();
    }

    [TearDown]
    public void Cleanup() => _services.Dispose();

    [Test]
    public void The_http_context_has_the_request_services()
    {
        var httpContext = CreateHttpContext();

        Assert.That(httpContext.RequestServices, Is.Not.Null);
    }

    [Test]
    public async Task A_payment_request_posts_its_form_to_the_bank()
    {
        var html = await TransportWithPostAsync(CreateHttpContext());

        Assert.That(html, Does.Contain("action=\"https://bank.test/pay\""));
        Assert.That(html, Does.Contain("name=\"token\""));
    }

    [Test]
    public async Task The_posted_form_uses_the_nonce_of_the_options()
    {
        var html = await TransportWithPostAsync(CreateHttpContext(options => options.NonceFactory = _ => "nonce-from-options"));

        Assert.That(html, Does.Contain("nonce=\"nonce-from-options\""));
    }

    private HttpContext CreateHttpContext(System.Action<Parbad.Options.ParbadOptions>? configureOptions = null)
    {
        var builder = ParbadBuilder.CreateDefaultBuilder()
                                   .ConfigureHttpContext(httpContext => httpContext.UseOwin(_ => _owinContext));

        if (configureOptions != null) builder.ConfigureOptions(configureOptions);

        _services = builder.Services.BuildServiceProvider();

        return _services.CreateScope().ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext!;
    }

    private async Task<string> TransportWithPostAsync(HttpContext httpContext)
    {
        var result = PaymentRequestResult.SucceedWithPost("Default",
                                                          httpContext,
                                                          "https://bank.test/pay",
                                                          new Dictionary<string, string> { ["token"] = "123" });

        await result.GatewayTransporter.TransportAsync();

        return Encoding.UTF8.GetString(((MemoryStream)_owinContext.Response.Body).ToArray());
    }
}
