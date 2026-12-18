using FilaVirtual.Services;
using Microsoft.Extensions.Logging;

namespace FilaVirtual
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();
            builder.Services.AddSingleton<AppLifecycleService>();

            var baseUrl = DeviceInfo.Platform == DevicePlatform.Android
           ? "http://10.0.2.2:5213/"
           : "http://localhost:5213/";


            builder.Services.AddSingleton(new HttpClient { BaseAddress = new Uri(baseUrl) });
            builder.Services.AddSingleton<FilaApiClient>();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
