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
            builder.Services.AddSingleton<INpcChatService, OllamaNpcChatService>();

            // The app holds a single conversation for as long as it runs.
            builder.Services.AddSingleton<ConversationSession>();
            builder.Services.AddTransient<MainPage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
