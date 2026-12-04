using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Calculator.Web.Pages;

// Errors can be re-executed for a failed POST, which must not require a token again.
[IgnoreAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ErrorModel : PageModel
{
    public int Code => Response.StatusCode;
    public string Heading => Code == 404 ? "Page not found" : "Something went wrong";

    public string Detail => Code switch
    {
        404 => "The page you asked for does not exist.",
        400 => "Your session may have expired. Go back to the calculator and try again.",
        _ => "Please try again later."
    };

    public void OnGet() { }
    public void OnPost() { }
}
