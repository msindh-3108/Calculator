using Calculator.Core;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Calculator.Client;

/// <summary>
/// The calculator screen. <see cref="ExpressionPad"/> holds the typing rules and
/// <see cref="CalculatorApi"/> talks to the server.
/// </summary>
public partial class CalculatorScreen(CalculatorApi api, IJSRuntime browser, NavigationManager navigation)
    : ComponentBase
{
    private const string ModeKey = "calculator.mode";
    private const string AngleKey = "calculator.angleUnit";

    private static readonly (string Label, string Name, string Insert)[] ScientificKeys =
    [
        ("(", "Open bracket", "("), (")", "Close bracket", ")"), ("%", "Percent", "%"),
        ("sin", "Sine", "sin ("), ("cos", "Cosine", "cos ("), ("tan", "Tangent", "tan ("), ("n!", "Factorial", "!"),
        ("sin⁻¹", "Inverse sine", "asin ("), ("cos⁻¹", "Inverse cosine", "acos ("),
        ("tan⁻¹", "Inverse tangent", "atan ("), ("√", "Square root", "sqrt ("),
        ("ln", "Natural logarithm", "ln ("), ("log", "Logarithm base 10", "log ("), ("x²", "Square", "^ 2"),
        ("xʸ", "Power", "^"), ("π", "Pi", "pi"), ("e", "Euler's number", "e"),
        ("10ˣ", "Ten to the power", "10 ^"), ("x⁻¹", "Reciprocal", "^ -1")
    ];

    private static readonly (string Label, string Name, string Insert)[] OperatorKeys =
        [("÷", "Divide", "/"), ("×", "Multiply", "*"), ("−", "Subtract", "-"), ("+", "Add", "+")];

    private readonly ExpressionPad pad = new();
    private IReadOnlyList<CalculationResponse> history = [];
    private ElementReference readout;
    private AngleUnit angle = AngleUnit.Degrees;
    private string? error;
    private bool scientific;
    private bool loading = true;
    private bool busy;
    private bool confirmingClear;

    private string SizeClass => pad.Display.Length switch
    {
        > 28 => "is-longest",
        > 16 => "is-long",
        _ => ""
    };

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        // The browser remembers the mode, and the angle unit until the tab closes.
        scientific = await browser.InvokeAsync<string?>("localStorage.getItem", ModeKey) == "scientific";
        if (await browser.InvokeAsync<string?>("sessionStorage.getItem", AngleKey) == nameof(AngleUnit.Radians))
        {
            angle = AngleUnit.Radians;
        }

        await CallAsync(LoadHistoryAsync);
        await readout.FocusAsync(preventScroll: true);
        loading = false;
        StateHasChanged();
    }

    private async Task PressAsync(Action key)
    {
        if (busy) return;
        error = null;
        confirmingClear = false;
        key();
        await readout.FocusAsync(preventScroll: true);
    }

    private async Task EqualsAsync()
    {
        if (busy) return;
        error = null;
        confirmingClear = false;
        if (pad.Done || pad.IsEmpty) return;

        busy = true;
        await CallAsync(async () =>
        {
            var calculation = await api.CalculateAsync(pad.Expression, angle);
            pad.ShowResult(calculation.Expression, calculation.Result, calculation.FromCache);
            await LoadHistoryAsync();
        });
        busy = false;
        await readout.FocusAsync(preventScroll: true);
    }

    private Task OnKeyAsync(KeyboardEventArgs press)
    {
        if (press.CtrlKey || press.MetaKey || press.AltKey) return Task.CompletedTask;

        return press.Key switch
        {
            "Enter" or "=" => EqualsAsync(),
            "Backspace" => PressAsync(pad.Backspace),
            "Escape" => PressAsync(pad.Clear),
            [var c] when char.IsAsciiDigit(c) || c == '.' => PressAsync(() => pad.Digit(c)),
            "+" or "-" or "*" or "/" or "^" or "(" or ")" or "!" or "%" => PressAsync(() => pad.Insert(press.Key)),
            _ => Task.CompletedTask
        };
    }

    private async Task SetModeAsync(bool useScientific)
    {
        scientific = useScientific;
        await browser.InvokeVoidAsync("localStorage.setItem", ModeKey, useScientific ? "scientific" : "basic");
    }

    private async Task ToggleAngleAsync()
    {
        angle = angle == AngleUnit.Degrees ? AngleUnit.Radians : AngleUnit.Degrees;
        await browser.InvokeVoidAsync("sessionStorage.setItem", AngleKey, angle.ToString());
    }

    // Clearing history cannot be undone, so it takes a second click.
    private async Task ClearHistoryAsync()
    {
        if (!confirmingClear)
        {
            confirmingClear = true;
            return;
        }

        confirmingClear = false;
        await CallAsync(async () =>
        {
            await api.ClearAsync();
            await LoadHistoryAsync();
        });
    }

    private async Task LoadHistoryAsync() => history = await api.HistoryAsync();

    private async Task CallAsync(Func<Task> request)
    {
        try
        {
            await request();
        }
        catch (SignedOutException)
        {
            navigation.NavigateTo("Login", forceLoad: true);
        }
        catch (ApiException failure)
        {
            error = failure.Message;
        }
    }
}
