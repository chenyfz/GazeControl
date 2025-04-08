using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GazeControl.Services;

public class WebController
{
    public static void StartWebServer()
    {
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseUrls("http://localhost:5000");

        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy
                    .AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader();
            });
        });
        
        builder.Environment.EnvironmentName = Environments.Development;

        var app = builder.Build();
        app.UseCors();

        app.MapPost("/map-calibration", CalibrationService.MapCalibrationPoints);
        app.Run();
    }
}