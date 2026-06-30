// ... (???? ??? Usings)

using JobBoard.Domain.Model;
using JobBoard.Infrastructure.Data;
using JobBoard.Infrastructure.MappingHelper;
using JobBoard.Infrastructure.Repository;
using JobBoard.Infrastructure.Repository.Implementation;
using JobBoard.Infrastructure.Repository.IServicesRepository;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

namespace Job_Board_Graduation_Project
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);


            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            });
            // 1. Add services
            builder.Services.AddControllers().ConfigureApiBehaviorOptions(option =>
            {
                option.SuppressModelStateInvalidFilter = true;
            });

            // DbContext
            builder.Services.AddDbContext<JobBoard_DBContext>(option =>
            {
                option.UseSqlServer(
                    builder.Configuration.GetConnectionString("JobBoardConnectionString"),
                    sqlServerOptions => sqlServerOptions.EnableRetryOnFailure()
                );
            });

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSignalR();

            // Identity
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(option=>
            {
                option.Password.RequireDigit = true;
                option.Password.RequireLowercase = true;
                option.Password.RequireUppercase = true;
                option.Password.RequireNonAlphanumeric = true;
                option.Password.RequiredLength = 6;
                option.SignIn.RequireConfirmedAccount = true;
            })
                            .AddEntityFrameworkStores<JobBoard_DBContext>().AddDefaultTokenProviders();
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddTransient<IEmailSender, EmailSender>();
            builder.Services.AddHttpClient<IGeminiService, GeminiService>(client => {
                client.Timeout = TimeSpan.FromMinutes(3); 
            }); 
            builder.Services.AddScoped<JobMapper>();
            builder.Services.AddScoped<IEmailTemplateService, EmailTemplateService>();
            builder.Services.AddHttpClient<IInterviewAiClient, InterviewAiClient>(client =>
            {
                client.BaseAddress = new Uri(builder.Configuration["Microservices:InterviewAiBaseUrl"]);
                client.Timeout = TimeSpan.FromMinutes(4);
            });
            builder.Services.AddAuthentication(option =>
            {
                option.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;

                option.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;

                option.DefaultSignInScheme = IdentityConstants.ExternalScheme;
            })
            .AddJwtBearer(options =>
            {
                options.SaveToken = true;
                options.RequireHttpsMetadata = false; 
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidAudience = builder.Configuration["JWT:Audience"],
                    ValidIssuer = builder.Configuration["JWT:Issuer"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JWT:Key"]))
                };
            });

            builder.Services.Configure<CookiePolicyOptions>(options =>
            {
                options.MinimumSameSitePolicy = SameSiteMode.None;
                options.Secure = CookieSecurePolicy.Always; 
            });

            // 3. Swagger Configuration (One place is enough)
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "Job Board API", Version = "v1" });
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    In = ParameterLocation.Header,
                    Description = "Please enter token",
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    BearerFormat = "JWT",
                    Scheme = "bearer"
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                        },
                        new string[] { }
                    }
                });
            });

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("MyPolicy", b =>
                {
                    b.SetIsOriginAllowed(origin => true) // Allow any origin
                     .AllowAnyMethod()
                     .AllowAnyHeader()
                     .AllowCredentials(); 
                });
            });

            //Add Google and Github Authentication
            builder.Services.AddAuthentication()
                .AddGoogle(options =>
                {
                    options.ClientId = builder.Configuration["Google:ClientId"]!;
                    options.ClientSecret = builder.Configuration["Google:ClientSecret"]!;
                })
                  .AddGitHub(options =>
                  {
                      options.ClientId = builder.Configuration["GitHub:ClientId"]!;
                      options.ClientSecret = builder.Configuration["GitHub:ClientSecret"]!;
                      options.Scope.Add("user:email");
                      options.CallbackPath = "/signin-github";
                  });
            builder.Services.AddHttpClient();
            var app = builder.Build();
            app.UseStaticFiles(); 
            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

                string[] roleNames = { Helper.AdminRole, Helper.JobSeekerRole, Helper.EmployerRole };

                foreach (var roleName in roleNames)
                {
                    var roleExist = await roleManager.RoleExistsAsync(roleName);
                    if (!roleExist)
                    {
                        await roleManager.CreateAsync(new IdentityRole(roleName));
                    }
                }
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

                var adminEmail = "minaaymn3748@gmail.com";
                var adminPassword = "Admin123*";

                var adminUser = await userManager.FindByEmailAsync(adminEmail);

                if (adminUser == null)
                {
                    var user = new ApplicationUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        FirstName = "Mina",
                        LastName = "Ayman",
                        EmailConfirmed = true,
                        PhoneNumber = "01287002879",
                        UserType = Helper.AdminRole,
                        CurrentStatus = (int)Helper.UserStatus.Active,
                        CreatedAt = DateTime.UtcNow,    
                    };

                    var createResult = await userManager.CreateAsync(user, adminPassword);

                    if (createResult.Succeeded)
                    {
                        await userManager.AddToRoleAsync(user, Helper.AdminRole);
                    }
                }
            }
            // 4. Configure Pipeline (The Correct Order)
            app.UseSwagger();
            app.UseSwaggerUI();
            app.UseForwardedHeaders();     
            app.UseCors("MyPolicy");
            app.UseHttpsRedirection();
            app.UseCookiePolicy();
            app.UseAuthentication(); 
            app.UseAuthorization(); 

            app.MapControllers();
            app.Run();
        }
    }
}