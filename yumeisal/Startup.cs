using Hangfire;
using Hangfire.MemoryStorage;
using Hangfire.SqlServer;
using KSIKernel_Core;
using yumeisal.App_Libs;
using yumeisal.Filters;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.WebEncoders;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.StaticFiles;

namespace yumeisal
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
			services.AddControllersWithViews().AddRazorRuntimeCompilation();

			services.AddDistributedMemoryCache();

			services.Configure<CookiePolicyOptions>(options =>
			{
				options.CheckConsentNeeded = context => false; // consent required
				options.MinimumSameSitePolicy = SameSiteMode.None;
			});

			services.AddSession(options =>
			{
				options.Cookie.HttpOnly = true;
				options.IdleTimeout = TimeSpan.FromHours(2);
			});



			services.AddHttpContextAccessor();

			services.AddSingleton<IActionContextAccessor, ActionContextAccessor>();

			services.AddSingleton<IConfiguration>(Configuration);

			services.AddSingleton(HtmlEncoder.Create(UnicodeRanges.All));

			services.AddMvc(options => options.EnableEndpointRouting = false);

			services.AddRazorPages();

			services.AddLocalization(options =>
			{
				options.ResourcesPath = "Resources";
			});

			// Add Hangfire services.
			services.AddHangfire(configuration => configuration
				.SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
				.UseSimpleAssemblyNameTypeSerializer()
				.UseRecommendedSerializerSettings()
				.UseMemoryStorage());

			// Add the processing server as IHostedService
			services.AddHangfireServer();

			services.AddMvc().AddViewLocalization(LanguageViewLocationExpanderFormat.Suffix);

			services.Configure<RequestLocalizationOptions>(options =>
			{
				var supportedCultures = new[]
				{
					new CultureInfo("zh-TW"),
					new CultureInfo("zh-CN"),
					new CultureInfo("en-US")
				};
				//options.DefaultRequestCulture = new RequestCulture(culture: "zh-TW", uiCulture: "zh-TW");
				options.SupportedCultures = supportedCultures;
				options.SupportedUICultures = supportedCultures;

				options.RequestCultureProviders.Insert(0, new CustomRequestCultureProvider(context =>
				{
					var currentLanguage = context.Request.Cookies["_culture"];
					var defaultLanguage = string.IsNullOrEmpty(currentLanguage) ? "zh-TW" : currentLanguage;

					if (defaultLanguage != "zh-CN" && defaultLanguage != "zh-TW")
					{
						defaultLanguage = "zh-TW";
					}

					return Task.FromResult(new ProviderCultureResult(defaultLanguage, defaultLanguage));
				}));
			});

			services.Configure<WebEncoderOptions>(options =>
			{
				options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All);
			});

			services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");

			services.AddAuthentication().AddCookie(c => c.Cookie.HttpOnly = true);
		}

		// This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
		public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
		{
			if (env.IsDevelopment())
			{
				app.UseDeveloperExceptionPage();
			}
			else
			{
				app.UseExceptionHandler("/Home/Error");
				// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
				app.UseHsts();
			}

			app.UseVirtualDirectory("images", physicalDirectory: @"D:\IIS\YumeiSal\wwwroot\images");

			app.Use(async (context, next) =>
			{
				context.Response.Headers.Add("Content-Security-Policy", "default-src 'none'; script-src 'self' 'unsafe-eval' 'unsafe-inline' data:; img-src 'self' 'unsafe-eval' 'unsafe-inline' data:; frame-src 'self' 'unsafe-eval' 'unsafe-inline'; style-src 'self' 'unsafe-eval' 'unsafe-inline';  font-src 'self' 'unsafe-eval' 'unsafe-inline'; connect-src 'self'; media-src 'self'");
				context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
				context.Response.Headers.Add("X-Xss-Protection", "1");
				context.Response.Headers.Add("X-Frame-Options", "SAMEORIGIN");
				await next();
			});

			app.UseHttpsRedirection();

			FastReport.Utils.RegisteredObjects.AddConnection(typeof(MsSqlDataConnection));
			app.UseFastReport();

			app.UseStaticFiles();

			app.UseSession();

			app.UseRouting();

			app.UseAuthorization();

			//進入hangfireDashboard前要先驗證
			var hangFireAuth = new DashboardOptions
			{
				Authorization = new[]
				{
				new HangFireAuthorizationFilter(app.ApplicationServices.GetService<IAuthorizationService>(),
				app.ApplicationServices.GetService<IHttpContextAccessor>())
				},
				AppPath = "/Home/Login"
			};
			app.UseHangfireDashboard("/hangfire", options: hangFireAuth);
			BackgroundJob.Enqueue(() => HangfireStartupScheduling.Run());

			//加入此片段
			var requestLocalizationOptions = app.ApplicationServices.GetService<IOptions<RequestLocalizationOptions>>().Value;
			app.UseRequestLocalization(requestLocalizationOptions);

			app.UseEndpoints(endpoints =>
			{
				endpoints.MapHangfireDashboard();
				//endpoints.MapDefaultControllerRoute();
				endpoints.MapControllerRoute(
				name: "areas",
				pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
				endpoints.MapControllerRoute(
				   name: "default",
				   pattern: "{controller=Home}/{action=Login}/{id?}");
				endpoints.MapControllerRoute(
				  name: "dashboard",
				  pattern: "{controller=Home}/{action=Index}/{id?}");



				endpoints.MapControllerRoute(
					name: "defaultApi",
					pattern: "api/{controller}/{action}/{id?}");
			});
		}
	}

	public static class IApplicationBuilderExtension
	{
		public static void UseVirtualDirectory(this IApplicationBuilder me, string virtualDirectory, string physicalDirectory)
		{
			me.Use(
				async (ctx, next) =>
				{
					// 比對 Request Path
					var match = Regex.Match(ctx.Request.Path.Value, $"^/{virtualDirectory}/(.+)", RegexOptions.IgnoreCase);

					if (match.Success)
					{
						// 用實體目錄路錄建立 FileProvider
						var fileProvider = new PhysicalFileProvider(physicalDirectory);

						// 使用相對路徑取得 FileInfo
						var fileInfo = fileProvider.GetFileInfo(match.Groups[1].Value);

						if (fileInfo.Exists)
						{
							// 取得預設的 ContentType Mappings
							var contentTypeProvider = new FileExtensionContentTypeProvider();

							// 依據檔案的副檔名取得 ContentType
							if (!contentTypeProvider.TryGetContentType(fileInfo.PhysicalPath, out var contentType))
							{
								contentType = "application/octet-stream";
							}

							ctx.Response.ContentType = contentType;

							// 回應靜態檔案內容
							await ctx.Response.SendFileAsync(fileInfo);
						}
						else
						{
							await next();
						}
					}
					else
					{
						await next();
					}
				});
		}
	}

	public class MsSqlDataConnection : FastReport.Data.DataConnectionBase
	{
		public override string QuoteIdentifier(string value, System.Data.Common.DbConnection connection)
		{
			return "\"" + value + "\"";
		}

		public override System.Type GetConnectionType()
		{
			return typeof(System.Data.SqlClient.SqlConnection);
		}

		public override System.Type GetParameterType()
		{
			return typeof(System.Data.SqlDbType);
		}

		public override System.Data.Common.DbDataAdapter GetAdapter(string selectCommand, System.Data.Common.DbConnection connection, FastReport.Data.CommandParameterCollection parameters)
		{
			System.Data.SqlClient.SqlDataAdapter adapter = new System.Data.SqlClient.SqlDataAdapter(selectCommand, connection as System.Data.SqlClient.SqlConnection);
			foreach (FastReport.Data.CommandParameter p in parameters)
			{
				System.Data.SqlClient.SqlParameter parameter = adapter.SelectCommand.Parameters.Add(p.Name, (System.Data.SqlDbType)p.DataType, p.Size);
				parameter.Value = p.Value;
			}
			return adapter;
		}
	}
}
