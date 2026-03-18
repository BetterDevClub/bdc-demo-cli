using BDCDemo.Api.Data;
using BDCDemo.Api.Features.Categories;
using BDCDemo.Api.Features.Products;
using BDCDemo.Api.Middleware;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSqlServerDbContext<AppDbContext>("sqldb");

builder.Services.AddProblemDetails();  // REQUIRED before UseExceptionHandler

builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Program>());
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));

builder.Services.AddOpenApi();
builder.Services.AddCors(opts =>
    opts.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Run migrations on startup (BEFORE app.Run)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseCors();

app.MapDefaultEndpoints();
app.MapOpenApi();

app.MapCategoriesEndpoints();
app.MapProductsEndpoints();

app.Run();

public partial class Program { }
