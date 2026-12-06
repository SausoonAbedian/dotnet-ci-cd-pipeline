using Vehicle.Calculations;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

// The image is built with the commit SHA baked in, so a running container can say which build it is.
var version = Environment.GetEnvironmentVariable("APP_VERSION") ?? "local";

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/work", () => Results.Ok(new
{
    version,
    host = Environment.MachineName,
    utc = DateTime.UtcNow,
}));

app.MapPost("/invoices/calculate", (InvoiceRequest request) =>
{
    try
    {
        return Results.Ok(InvoiceCalculator.Calculate(request));
    }
    catch (InvoiceValidationException ex)
    {
        return Results.ValidationProblem(ex.Errors.ToDictionary(e => e.Key, e => e.Value));
    }
});

app.Run();
