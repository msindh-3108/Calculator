using Calculator.Client;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// Runs in the browser. The calculator is drawn inside the page that the server sends.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<CalculatorScreen>("#calculator-app");
builder.Services.AddCalculatorClient(new Uri(builder.HostEnvironment.BaseAddress));
await builder.Build().RunAsync();
