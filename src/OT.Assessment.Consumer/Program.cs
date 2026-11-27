
using Microsoft.EntityFrameworkCore;
using OT.Assessment.Consumer.BackgroundServices;
using OT.Assessment.Consumer.Services;
using OT.Assessment.Infrastructure.Data;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<AssessmentDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));

builder.Services.AddScoped<WagerMessageProcessor>();

builder.Services.AddHostedService<CasinoWagerBackgroundService>();

var host = builder.Build();

host.Run();
