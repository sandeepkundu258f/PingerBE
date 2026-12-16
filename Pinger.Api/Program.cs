using Pinger.Api.Extensions;
using Pinger.Api.Hubs;

var builder = WebApplication.CreateBuilder(args);

//Load Isolated Configurations via custom Extension Methods
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddSwaggerConfiguration();

//Base Framework Services
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddSignalR();

const string allowSpecificOrigins = "_AllowSpecificOrigins";

//Add CORS services
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: allowSpecificOrigins,
        policy =>
        {
            policy.WithOrigins("http://localhost:4200", "http://192.168.0.10:4200")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials(); // Required: SignalR negotiate uses credentials mode 'include'
        });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Pinger API v1");
    });
}

app.UseHttpsRedirection();

app.UseCors(allowSpecificOrigins);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHub<DeviceHub>("/device-hub");

app.Run();