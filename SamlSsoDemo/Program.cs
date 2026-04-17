using ITfoxtec.Identity.Saml2;
using ITfoxtec.Identity.Saml2.MvcCore.Configuration;
using ITfoxtec.Identity.Saml2.Schemas.Metadata;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SamlSsoDemo.Configuration;

var builder = WebApplication.CreateBuilder(args);
var dataProtectionKeysDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DataProtectionKeys");

Directory.CreateDirectory(dataProtectionKeysDirectory);

builder.Services.AddControllersWithViews();
builder.Services
    .AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysDirectory));

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.LogoutPath = "/Auth/Logout";
        options.AccessDeniedPath = "/";
    });

builder.Services.AddSaml2();
builder.Services.AddHttpClient();
builder.Services.Configure<Saml2Options>(builder.Configuration.GetSection(Saml2Options.SectionName));
builder.Services.AddSingleton(sp =>
{
    var samlOptions = sp.GetRequiredService<IOptions<Saml2Options>>().Value;
    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();

    if (string.IsNullOrWhiteSpace(samlOptions.EntityId))
    {
        throw new InvalidOperationException("Saml2:EntityId is required.");
    }

    if (string.IsNullOrWhiteSpace(samlOptions.IdPMetadata))
    {
        throw new InvalidOperationException("Saml2:IdPMetadata is required.");
    }

    var saml2Configuration = new Saml2Configuration
    {
        Issuer = samlOptions.EntityId
    };

    saml2Configuration.AllowedAudienceUris.Add(samlOptions.EntityId);

    var entityDescriptor = new EntityDescriptor();
    entityDescriptor
        .ReadIdPSsoDescriptorFromUrlAsync(httpClientFactory, new Uri(samlOptions.IdPMetadata))
        .GetAwaiter()
        .GetResult();

    if (entityDescriptor.IdPSsoDescriptor is null)
    {
        throw new InvalidOperationException("Unable to load the IdP SSO descriptor from the metadata URL.");
    }

    var singleSignOnService = entityDescriptor.IdPSsoDescriptor.SingleSignOnServices.FirstOrDefault();
    if (singleSignOnService?.Location is null)
    {
        throw new InvalidOperationException("The IdP metadata does not expose a Single Sign-On endpoint.");
    }

    saml2Configuration.SingleSignOnDestination = singleSignOnService.Location;

    foreach (var signingCertificate in entityDescriptor.IdPSsoDescriptor.SigningCertificates)
    {
        saml2Configuration.SignatureValidationCertificates.Add(signingCertificate);
    }

    return saml2Configuration;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
