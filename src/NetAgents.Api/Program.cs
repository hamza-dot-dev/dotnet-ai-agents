using NetAgents.Api.Extensions;
using NetAgents.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

// API services own controllers, Swagger, Application handler registration, and observability.
builder.Services.AddNetAgentsApi(builder.Configuration);
// Infrastructure owns provider selection and kernel creation.
builder.Services.AddNetAgentsInfrastructure();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// HTTPS redirection remains at the edge so lower layers stay transport-agnostic.
app.UseHttpsRedirection();

// Authorization is registered now so controllers can opt in without reshaping Program.cs.
app.UseAuthorization();

// Controllers stay thin and dispatch to Application use cases.
app.MapControllers();

app.Run();