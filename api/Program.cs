using Microsoft.EntityFrameworkCore;
using QuoteFlow.Api.Data;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("QuoteFlow")
		?? throw new InvalidOperationException(
				"Set the ConnectionStrings__QuoteFlow environment variable.");

builder.Services.AddDbContext<QuoteFlowDbContext>(options =>
		options.UseNpgsql(connectionString));
builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers();
app.Run();
