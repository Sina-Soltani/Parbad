// Copyright (c) Parbad. All rights reserved.
// Licensed under the GNU GENERAL PUBLIC License, Version 3.0. See License.txt in the project root for license information.

using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Parbad.Options;

namespace Parbad.Internal;

/// <inheritdoc />
public class DefaultGatewayTransporter : IGatewayTransporter
{
    private readonly HttpContext _httpContext;

    /// <summary>
    /// Initializes an instance of <see cref="DefaultGatewayTransporter"/>.
    /// </summary>
    /// <param name="httpContext"></param>
    /// <param name="descriptor"></param>
    public DefaultGatewayTransporter(HttpContext httpContext, GatewayTransporterDescriptor descriptor)
    {
        _httpContext = httpContext ?? throw new ArgumentNullException(nameof(httpContext));
        Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
    }

    /// <inheritdoc />
    public GatewayTransporterDescriptor Descriptor { get; }

    /// <inheritdoc />
    public virtual Task TransportAsync(CancellationToken cancellationToken = default)
    {
        if (Descriptor.Type == GatewayTransporterDescriptor.TransportType.Post)
        {
            string? nonce = null;

            // An HttpContext created outside the ASP.NET Core pipeline may have no request services; the form is then
            // rendered without a nonce.
            var parbadOptions = _httpContext.RequestServices?.GetService<IOptions<ParbadOptions>>();

            HttpResponseUtilities.AddNecessaryContents(_httpContext, "text/html");

            if (parbadOptions?.Value.NonceFactory != null)
            {
                nonce = parbadOptions.Value.NonceFactory(_httpContext);
            }

            var form = HtmlFormBuilder.CreateForm(Descriptor.Url, Descriptor.Form ?? Array.Empty<KeyValuePair<string, string>>(), nonce);

            var buffer = Encoding.UTF8.GetBytes(form);

            return _httpContext.Response.Body.WriteAsync(buffer, 0, buffer.Length, cancellationToken);
        }

        HttpResponseUtilities.AddNecessaryContents(_httpContext);

        _httpContext.Response.Redirect(Descriptor.Url);

        return Task.CompletedTask;
    }
}