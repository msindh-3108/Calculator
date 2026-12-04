using System.Security.Claims;
using System.Text.RegularExpressions;
using Calculator.Core;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Calculator.Web.Controllers;

/// <summary>
/// The calculator's Web API. It uses the sign-in cookie, so every request that changes
/// data must also carry an antiforgery token.
/// </summary>
[ApiController]
[Route("api/calculations")]
[Authorize]
[AutoValidateAntiforgeryToken]
[Produces("application/json")]
public sealed class CalculationsController(
    CalculatorService calculator, IHistoryRepository history, IOperationFactory operations) : ControllerBase
{
    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Missing user ID.");

    [HttpGet]
    public async Task<IEnumerable<CalculationResponse>> List(CancellationToken ct) =>
        (await history.ListAsync(UserId, ct)).Select(ToResponse);

    /// <summary>The token the client sends back with requests that change data.</summary>
    [HttpGet("token")]
    public AntiforgeryTokenResponse Token([FromServices] IAntiforgery antiforgery) =>
        new(antiforgery.GetAndStoreTokens(HttpContext).RequestToken!);

    [HttpPost]
    public async Task<ActionResult<CalculationResponse>> Calculate(CalculationRequest request, CancellationToken ct)
    {
        try
        {
            return ToResponse(await calculator.CalculateAsync(UserId, request.Expression, request.AngleUnit, ct));
        }
        catch (DivideByZeroException)
        {
            return Invalid("Cannot divide by zero.");
        }
        catch (OverflowException)
        {
            return Invalid("Result is outside the supported range.");
        }
        catch (Exception error) when (error is FormatException or ArithmeticException)
        {
            return Invalid(error.Message);
        }
    }

    [HttpDelete]
    public async Task<IActionResult> Clear(CancellationToken ct)
    {
        await history.ClearAsync(UserId, ct);
        return NoContent();
    }

    private ObjectResult Invalid(string message) =>
        Problem(detail: message, statusCode: StatusCodes.Status400BadRequest);

    private CalculationResponse ToResponse(Calculation calculation) => new(
        Describe(calculation.Expression), DecimalText.Format(calculation.Result), calculation.CreatedUtc,
        calculation.FromCache);

    // History is stored with keyboard symbols; people see ×, ÷, √ and π.
    private string Describe(string expression) =>
        Regex.Replace(expression, "[a-z]+|[*/^-]", match =>
            match.Value == "pi" ? "π"
            : match.Value == "-" ? "−"
            : operations.Find(match.Value)?.DisplaySymbol
              ?? operations.FindUnary(match.Value)?.DisplaySymbol
              ?? match.Value);
}
