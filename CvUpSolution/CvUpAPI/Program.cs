using CvUpAPI;
using CvUpAPI.DbAdmin;
using CvUpAPI.Startup;
using Database.models;
using DotNetEnv.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// This cleanly appends the file directly to the builder configuration instance
builder.Configuration.AddDotNetEnv(".env");
cvupdbContext.ConnectionString = builder.Configuration[cvupdbContext.ConnectionStringKey];
var mvc = builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

var apiKey = builder.Configuration["API_KEY"];
var host = builder.Configuration["QDRANT_HOST"];
var port = builder.Configuration["QDRANT_PORT"];
var _issuer = builder.Configuration["JWT_ISSUER"];
var _audience = builder.Configuration["JWT_AUDIENCE"];
var _secretKey = builder.Configuration["JWT_SECRET_KEY"];

string CorsPolicy = "_corsPolicy";

builder.Services.AddCors(options => options.AddPolicy(name: CorsPolicy,
                      builder =>  builder.WithOrigins("http://localhost:3030",
                        "http://localhost:3031",
                        "http://localhost:5173",
                        "http://82.166.239.93:8055",
                        "http://10.100.102.2:8055",
                        "http://10.100.102.3:8055",
                        "http://10.100.102.5:8055",
                        "http://10.100.102.7:8055",
                        "http://10.100.102.9:8055",
                        "http://10.100.102.10:8055",
                        "http://10.100.102.11:8055",
                        "http://10.100.102.12:8055",
                        "http://10.100.102.19:8055",
                        "http://10.100.102.20:8055",
                        "http://10.100.102.21:8055",
                        "http://10.100.102.22:8055",
                        "http://10.100.102.23:8055",
                        "http://localhost:8055",
                     
                        "http://82.166.239.93:8075",
                        "http://10.100.102.11:8075",
                        "http://localhost:8075",

                        "http://10.100.102.27:8075",

                        "http://82.166.239.93:8011",
                        "http://10.100.102.3:8011",
                        "http://localhost:8011").AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(o =>
{
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = _issuer,
        ValidAudience = _audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey!)),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateIssuerSigningKey = true,
        ValidateLifetime = true,
        //ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(option =>
{
    option.SwaggerDoc("v1", new OpenApiInfo { Title = "Demo API", Version = "v1" });
    option.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Please enter a valid token",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        BearerFormat = "JWT",
        Scheme = "Bearer",
    });
    option.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type=ReferenceType.SecurityScheme,
                                Id="Bearer"
                            }
                        },
                        new string[]{}
                    }
                });
});


// Add services to the container.
builder.Services.RegisterServices(builder);
builder.AddDbAdmin(mvc);

//builder.Services.AddControllers();
//// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
//builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.UsePathBase("/api");

app.UseCors(CorsPolicy);
//app.UseCors(builder =>
//{
//    builder
//    .AllowAnyOrigin()
//    .AllowAnyMethod()
//    .AllowAnyHeader();
//});

// Configure the HTTP request pipeline.
app.ConfigureSwagger();

//if (app.Environment.IsDevelopment())
//{
//    app.UseSwagger();
//    app.UseSwaggerUI();
//}

//app.UseHttpsRedirection();

app.UseDbAdmin();

app.UseAuthentication();

app.Use(async (context, next) => {
    if (context.User != null && context.User.Identity != null &&  context.User.Identity != null && context.User.Identity.IsAuthenticated )
    {
        var claimsIdentity = context.User.Identity as ClaimsIdentity;

        if (claimsIdentity != null)
        {
            Globals.CompanyId =  Int32.Parse(claimsIdentity.FindFirst("CompanyId")!.Value);
            Globals.UserId =  Int32.Parse(claimsIdentity.FindFirst("UserId")!.Value);
        }
    }

    await next();
});

app.UseAuthorization();

app.MapControllers();

app.Run();
