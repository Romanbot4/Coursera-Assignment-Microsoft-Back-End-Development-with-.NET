using UserManagementWebApi.Services;

var builder = WebApplication.CreateBuilder();

builder.WebHost.ConfigureKestrel(option => option.ListenAnyIP(5009));

builder.Services.AddSingleton<IUserService, InMemoryUserService>();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddOpenApi();

builder.Services.AddSwaggerGen();

builder.Services.AddControllers();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapOpenApi();

app.MapControllers();

app.Run();
