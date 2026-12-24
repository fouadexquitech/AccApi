using AccApi.Repository;
using AccApi.Repository.Interfaces;
using AccApi.Repository.Managers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;

namespace AccApi
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddCors(options =>
            {
                options.AddPolicy("AllowAll",
                    builder =>
                    {
                        builder
                        .AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader();
                    });
            });
            services.AddControllers();
            services.AddHttpClient();


            services.AddDbContext<AccDbContext>(opts => opts.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));
            services.AddDbContext<MasterDbContext>(opts => opts.UseSqlServer(Configuration.GetConnectionString("MasterConnection")));
            services.AddDbContext<PolicyDbContext>(opts => opts.UseSqlServer(Configuration.GetConnectionString("PolicyConnection")));

            services.AddSingleton<GlobalLists>();
            services.AddSingleton<VendanCountries>();
            services.AddHostedService<DbWarmupService>();

            services.AddTransient<ISearchRepository, SearchRepository>();
            services.AddTransient<IPackageRepository, PackageRepository>();
            services.AddTransient<ISupplierRepository, SupplierRepository>();
            services.AddTransient<ISupplierPackagesRepository, SupplierPackagesRepository>();
            services.AddTransient<ISupplierPackagesRevRepository, SupplierPackagesRevRepository>();
            services.AddTransient<IRevisionDetailsRepository, RevisionDetailsRepository>();
            services.AddTransient<IlogonRepository, LogonRepository>();
            services.AddTransient<IConditionsRepository, ConditionsRepository>();
            services.AddTransient<IComparisonGroupRepository, ComparisonGroupRepository>();
            services.AddTransient<ICurrencyConverterRepository, CurrencyConverterRepository>();
            services.AddTransient<IDashboardRepository, DashboardRepository>();

            // AI Vendan Agent (Claude) – read-only tools + chat service
            services.AddTransient<IAiAgentToolsRepository, AiAgentToolsRepository>();
            services.AddTransient<IAiAgentService, AiAgentService>();
            services.AddAutoMapper(typeof(AutoMapperProfile).Assembly);

            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "AccApi", Version = "v1" });
            });

            Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JFaF5cXGRCf1NpR2JGfV5ycUVEal9TTnJZUiweQnxTdEBiWX5acHZWRGRaUUF0XkleYg==");
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {        
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();          
            }

            app.UseSwagger();
            app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "AccApi v1"));

            //app.UseHttpsRedirection();

            app.UseRouting();

            app.UseCors("AllowAll");

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }
    }
}
