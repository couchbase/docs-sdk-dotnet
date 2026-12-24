using Couchbase.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Couchbase.Docs.Examples.Howtos.DependencyInjection.WebStartup
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        // tag::configureservices[]
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers();

            services.AddCouchbase(Configuration.GetSection("Couchbase"));

            var credentials = Configuration.GetSection("ClusterCredentials");
            services.Configure<ClusterOptions>(options =>
                options.WithPasswordAuthentication(credentials["UserName"], credentials["Password"]));

            services.AddCouchbaseBucket<INamedBucketProvider>("");
        }
          // end::configureservices[]

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        // tag::configure[]
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, IHostApplicationLifetime applicationLifetime)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.UseRouting();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });

            
             applicationLifetime.ApplicationStopped.Register(async () =>
                {
                    await app.ApplicationServices.GetRequiredService<ICouchbaseLifetimeService>().CloseAsync()
                        .ConfigureAwait(false);
                }
            );
        }
        // end::configure[]
    }
}