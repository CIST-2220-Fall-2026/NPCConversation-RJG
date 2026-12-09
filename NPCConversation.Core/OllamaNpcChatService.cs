// -----------------------------------------------------------------------
// <copyright file="OllamaNpcChatService.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

using System.Runtime.CompilerServices;
using OllamaSharp;
using OllamaSharp.Models.Chat;

namespace NPCConversation.Core;

/// <summary>
/// Talks to an Ollama server through OllamaSharp.
/// </summary>
/// <remarks>
/// Uses the low-level <c>ChatAsync</c> call rather than OllamaSharp's
/// stateful <c>Chat</c> class, because <see cref="ConversationSession"/>
/// owns the history and builds the full message list for every request.
/// </remarks>
public sealed class OllamaNpcChatService : INpcChatService
{
    private readonly IOllamaApiClient client;

    /// <summary>
    /// Initializes a new instance of the <see cref="OllamaNpcChatService"/> class.
    /// </summary>
    /// <param name="client">The OllamaSharp client for the server to use.</param>
    public OllamaNpcChatService(IOllamaApiClient client)
    {
        this.client = client;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<string>> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        var models = await client.ListLocalModelsAsync(cancellationToken).ConfigureAwait(false);
        return models
            .Select(model => model.Name)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<string> StreamReplyAsync(
        string model,
        IReadOnlyList<Message> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = new ChatRequest
        {
            Model = model,
            Messages = messages.ToList(),
            Stream = true,
        };

        await foreach (var chunk in client.ChatAsync(request, cancellationToken).ConfigureAwait(false))
        {
            var content = chunk?.Message?.Content;
            if (!string.IsNullOrEmpty(content))
            {
                yield return content;
            }
        }
    }
}
