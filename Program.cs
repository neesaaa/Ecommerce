using DomainLayer.Contarcts;
using DomainLayer.Exceptions;
using DomainLayer.Models.IdentityModule;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Persentation.Data;
using Persistence;
using Persistence.Data;
using Persistence.Identity;
using Service;
using Service.profiles;
using ServiceAbstraction;
using StackExchange.Redis;
using System.Text.Json;

namespace test3
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers();

            // AutoMapper
            builder.Services.AddAutoMapper(cfg =>
            {
                cfg.AddProfile<ProductProfile>();
            });

            // Application services
            builder.Services.AddTransient<IDataSeeding, DataSeeding>();
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<IServiceMnager, ServiceManger>();

            // EF Core
            builder.Services.AddDbContext<StoreDbContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
            });

            builder.Services.AddDbContext<StoreIdentityDbContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("IdentityConnection"));
            });
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>().
                AddEntityFrameworkStores<StoreIdentityDbContext>();
            // Swagger
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services.AddScoped<IBasketRepo, BasketRepo>();
            builder.Services.AddSingleton<IConnectionMultiplexer>( (_) =>
            {
                return ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis"));
            });
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "Bearer";
                options.DefaultChallengeScheme = "Bearer";
            }).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer=true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidAudience = builder.Configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"])),
                };
            });

            var app = builder.Build();

            // Seed database
            using var scope = app.Services.CreateScope();
            var obj = scope.ServiceProvider.GetRequiredService<IDataSeeding>();
            obj.DataSeedAsync();
            obj.IndetityDataSeedAsync();


            app.Use(async (RequestContext, NextMiddleWare) =>
            {
                try
                {
                    await NextMiddleWare.Invoke();

                    if(RequestContext.Response.StatusCode== StatusCodes.Status404NotFound)
                    {
                        RequestContext.Response.ContentType = "application/json";
                        var response = new
                        {
                            statusCode = 404,
                            message = "Endpoint not found"
                        };
                        await RequestContext.Response.WriteAsync(JsonSerializer.Serialize(response));
                    }
                }
                catch(Exception e)
                {

                    var res = e switch
                    {
                        NotFoundException => StatusCodes.Status404NotFound,
                        UnauthorizedException => StatusCodes.Status401Unauthorized,
                        BAdRequestException badreq=> StatusCodes.Status400BadRequest,
                        _ => StatusCodes.Status500InternalServerError,
                        
                    };
                    await RequestContext.Response.WriteAsJsonAsync(res);
                }
            });

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API v1");
                    c.RoutePrefix = string.Empty; // Swagger at root "/"
                });
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseAuthorization();
            app.MapControllers();

            app.Run();
        }
    }
}
