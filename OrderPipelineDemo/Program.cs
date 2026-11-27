using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderPipelineDemo;

var builder = FunctionsApplication.CreateBuilder(args);

builder.Services.AddSingleton(_ =>
    new BlobContainerClient(builder.Configuration["AzureWebJobsStorage"], "invoices"));

builder.Services.AddHttpClient<ICarrier, HttpCarrier>(http =>
    http.BaseAddress = new Uri(builder.Configuration["CarrierApiUrl"]!));
builder.Services.AddSingleton<ShipmentHandler>();

builder.Build().Run();
