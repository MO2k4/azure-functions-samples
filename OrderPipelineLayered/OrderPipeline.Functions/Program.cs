using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderPipeline.Application;
using OrderPipeline.Infrastructure;

var builder = FunctionsApplication.CreateBuilder(args);

builder.Services.AddSingleton<IssueInvoice>();
builder.Services.AddInfrastructure(builder.Configuration["AzureWebJobsStorage"]!);

builder.Build().Run();
