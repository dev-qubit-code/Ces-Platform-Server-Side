using Asp.Versioning;
using Ces_Platform_Server_Side.Interfaces;
using Ces_Platform_Server_Side.Repositories;
using Ces_Platform_Server_Side.Services;
using Ces_Platform_Server_Side.Validators;
using FluentValidation;
using FluentValidation.AspNetCore;
using Ces_Platform_Server_Side.Exceptions;
using Microsoft.EntityFrameworkCore;
using Ces_Platform_Server_Side.OpenApi.Transformers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Ces_Platform_Server_Side.Enums;
using Ces_Platform_Server_Side.Extensions;
using Ces_Platform_Server_Side.Services.Hosted;
using Microsoft.AspNetCore.DataProtection;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;

namespace Ces_Platform_Server_Side;


public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        services
                .AddCustomProblemDetails()
                .AddCustomApiVersioning()
                .AddApiDocumentation()
                .AddExceptionHandling()
                .AddController()
                .AddValidation()
                .AddDatabase(configuration)
                .AddCorsFunc()
                .AddJwtAuthentication(configuration)
                .AddAuthorizationPolicies()
                .AddCaching()
                .AddHttpContextAccessor()
                .AddDataEncryption()
                .AddBusinessServices(configuration);

        return services;
    }

    public static IServiceCollection AddCustomProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = (context) =>
            {
                // add key value pair to the problem details
                //context.ProblemDetails.Extensions  
            };
        });

        return services;
    }


    public static IServiceCollection AddCustomApiVersioning(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        }).AddMvc()
        .AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

        return services;
    }

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        string[] versions = ["v1"];

        foreach (var version in versions)
        {
            services.AddOpenApi(version, options =>
            {
                // Versioning config
                options.AddDocumentTransformer<VersionInfoTransformer>();

                // Security Scheme config
                options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
                options.AddOperationTransformer<BearerSecuritySchemeTransformer>();
            });
        }
        return services;
    }

    public static IServiceCollection AddExceptionHandling(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        return services;
    }

    public static IServiceCollection AddController(this IServiceCollection services)
    {
        services.AddControllers();
        return services;
    }

    public static IServiceCollection AddValidation(this IServiceCollection services)
    {
        services.AddFluentValidationAutoValidation();
        services.AddValidatorsFromAssemblyContaining<CreateUserRequestValidator>();
        return services;
    }

    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(op => 
        {
            op.UseSqlServer(configuration.GetConnectionString("Default"));
        }); 
        return services;
    }

    public static IServiceCollection AddCorsFunc(this IServiceCollection services)
    {
        services.AddCors(op => op.AddDefaultPolicy(bu => bu.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

        return services;
    }

    public static IServiceCollection AddCaching(this IServiceCollection services)
    {
        services.AddMemoryCache();

        return services;
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer(options =>
        {
            var jwtSettings = configuration.GetSection("JwtSettings");

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ClockSkew = TimeSpan.Zero,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings["Issuer"],
                ValidAudience = jwtSettings["Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(
                        jwtSettings["SecretKey"] ?? throw new ArgumentNullException("secret key is null")
                    ))
            };
        });

        return services;
    }

    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy("Admin", p => p.RequireRole(UserRole.Admin.ToString()));

            options.AddPolicy("Manager/Admin", p => p.RequireRole([
                UserRole.Manager.ToString(),
                UserRole.Admin.ToString()
                ]));
        });
        return services;
    }

    public static IServiceCollection AddDataEncryption(this IServiceCollection services)
    {
        services.AddDataProtection().PersistKeysToDbContext<AppDbContext>();

        return services;
    }

    public static IServiceCollection AddBusinessServices(this IServiceCollection services,IConfiguration configuration)
    {
        
        services.AddScoped<IUserRepository,UserRepository>();
        services.AddScoped<IUserService,UserService>();
        
        services.AddScoped<IStudentInfoRepository,StudentInfoRepository>();
        services.AddScoped<IStudentInfoService,StudentInfoService>();

        services.AddScoped<INoteRepository, NoteRepository>();
        services.AddScoped<INoteService, NoteService>();
        
        services.AddScoped<ITeacherRepository,TeacherRepository>();
        services.AddScoped<ITeacherService,TeacherService>();

        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<ICourseService, CourseService>();

        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IReportService, ReportService>();

        services.AddScoped<IdentityService>();
      
        services.AddScoped<ITestRepository, TestRepository>();
        services.AddScoped<ITestService, TestService>();

        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<IArticleService, ArticleService>();

        services.AddScoped<ILogRepository, LogRepository>();
        services.AddScoped<ILogService, LogService>();
        services.AddScoped(typeof(ILoggerWrapper<>), typeof(LoggerWrapper<>));

        services.AddHostedService<CachingDeactivatedUsersHostedService>();

        services.AddScoped<IDriveRepository,DriveRepository>();
        services.AddSingleton(sp =>
        {
            var credential = CredentialFactory.FromJsonParameters<UserCredential>(new()
            {
                Type = configuration["Google:Type"],
                ClientId = configuration["Google:ClientId"],
                ClientSecret = configuration["Google:ClientSecret"],
                RefreshToken = configuration["Google:RefreshToken"]
            });

            return new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "Ces-Platform-Server-Side"
            });
        });

        return services;
    }
}