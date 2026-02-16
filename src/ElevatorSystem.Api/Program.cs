using ElevatorSystem.Api.Extensions;
using ElevatorSystem.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Services Configuration
builder.Services
    .AddElevatorConfiguration(builder.Configuration)
    .AddJwtAuthentication(builder.Configuration)
    .AddDatabase(builder.Configuration, builder.Environment)
    .AddCaching(builder.Configuration, builder.Environment)
    .AddElevatorServices(builder.Configuration)
    .AddSwaggerDocumentation()
    .AddCorsPolicies();

var app = builder.Build();

// Ensure database exists
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetService<ElevatorDbContext>();
    dbContext?.Database.EnsureCreated();
}

// Middleware Pipeline
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Elevator API v1");
    c.RoutePrefix = string.Empty;
});

app.UseCors("ReactApp");
app.UseAuthentication();
app.UseAuthorization();

// Map all API endpoints
app.MapElevatorEndpoints();

app.Run();
