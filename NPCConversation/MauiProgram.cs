using Microsoft.Extensions.Logging;
using NPCConversation.Core;
using OllamaSharp;

namespace NPCConversation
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
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // One shared client for the local Ollama server; it is thread-safe and reuses its HTTP connection.
            builder.Services.AddSingleton<IOllamaApiClient>(_ => new OllamaApiClient(OllamaDefaults.Endpoint));

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
