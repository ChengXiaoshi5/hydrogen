using Microsoft.EntityFrameworkCore;
using HydrogenAPI.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using HydrogenAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi;
using HydrogenAPI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Hydrogen API",
        Version = "v1",
        Description = "Расход газа в нм³/ч, чистота в процентах. Создайте источники и потребителей, " +
            "затем добавьте подачи. Для отчётов нужен вход, для изменений нужна роль admin."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Вставьте токен без слова Bearer."
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = AuthOptions.ISSUER,

            ValidateAudience = true,
            ValidAudience = AuthOptions.AUDIENCE,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = AuthOptions.GetSymmetricSecurityKey()
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<Manager>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    context.Database.Migrate();

    var hasher = new PasswordHasher<User>();

    if (!context.Users.Any(user => user.Login == "admin"))
    {
        var admin = new User
        {
            Login = "admin",
            Role = "admin"
        };

        admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");
        context.Users.Add(admin);
    }

    if (!context.Users.Any(user => user.Login == "user"))
    {
        var user = new User
        {
            Login = "user",
            Role = "user"
        };

        user.PasswordHash = hasher.HashPassword(user, "User123!");
        context.Users.Add(user);
    }

    context.SaveChanges();
}

app.UseSwagger();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(
        "/swagger/v1/swagger.json",
        "Hydrogen API v1");
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
