using ImmoUnhinged.Infrastructure.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Register services following Clean Architecture dependency direction
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);

// Configure ProblemDetails for RFC 7807 error responses (§3.2)
builder.Services.AddProblemDetails();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
