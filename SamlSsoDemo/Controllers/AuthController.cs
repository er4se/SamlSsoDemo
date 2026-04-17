using ITfoxtec.Identity.Saml2;
using ITfoxtec.Identity.Saml2.MvcCore;
using ITfoxtec.Identity.Saml2.Schemas;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SamlSsoDemo.Configuration;

namespace SamlSsoDemo.Controllers;

[AllowAnonymous]
public class AuthController : Controller
{
    private const string RelayStateReturnUrlKey = "returnUrl";

    private readonly Saml2Configuration _saml2Configuration;
    private readonly Saml2Options _saml2Options;

    public AuthController(Saml2Configuration saml2Configuration, IOptions<Saml2Options> saml2Options)
    {
        _saml2Configuration = saml2Configuration;
        _saml2Options = saml2Options.Value;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        var relayState = new Dictionary<string, string>
        {
            [RelayStateReturnUrlKey] = string.IsNullOrWhiteSpace(returnUrl)
                ? Url.Action("Profile", "Home") ?? "/Home/Profile"
                : returnUrl
        };

        var binding = new Saml2RedirectBinding();
        binding.SetRelayStateQuery(relayState);

        var request = new Saml2AuthnRequest(_saml2Configuration)
        {
            AssertionConsumerServiceUrl = string.IsNullOrWhiteSpace(_saml2Options.ReturnUrl)
                ? null
                : new Uri(_saml2Options.ReturnUrl)
        };

        return binding.Bind(request).ToActionResult();
    }

    [HttpPost]
    public async Task<IActionResult> AssertionConsumerService()
    {
        var httpRequest = Request.ToGenericHttpRequest(validate: true);
        var saml2AuthnResponse = new Saml2AuthnResponse(_saml2Configuration);

        httpRequest.Binding.Unbind(httpRequest, saml2AuthnResponse);

        if (saml2AuthnResponse.Status != Saml2StatusCodes.Success)
        {
            throw new InvalidOperationException("SAML Response invalid.");
        }

        await saml2AuthnResponse.CreateSession(HttpContext);

        var relayState = httpRequest.Binding.GetRelayStateQuery();
        if (relayState.TryGetValue(RelayStateReturnUrlKey, out var returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Profile", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }
}
