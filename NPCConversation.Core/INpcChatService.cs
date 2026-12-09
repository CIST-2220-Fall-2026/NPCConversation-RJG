// -----------------------------------------------------------------------
// <copyright file="INpcChatService.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

using OllamaSharp.Models.Chat;

namespace NPCConversation.Core;

/// <summary>
/// The app's connection to the language model that voices the NPC.
/// </summary>
/// <remarks>
/// Kept as an interface so <see cref="ConversationSession"/> can be tested
/// with a fake service instead of a running Ollama server.
/// </remarks>
public interface INpcChatService
{
    /// <summary>
    /// Gets the names of the models installed on the server, sorted alphabetically.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The model names; empty when no models are installed.</returns>
    /// <exception cref="HttpRequestException">The server could not be reached.</exception>
    Task<IReadOnlyList<string>> ListModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks the model for its next reply and streams the text back as it is generated.
    /// </summary>
    /// <param name="model">The name of the installed model to use.</param>
    /// <param name="messages">The full conversation to send, oldest first.</param>
    /// <param name="cancellationToken">Cancels the request and stops the stream.</param>
    /// <returns>The reply text in chunks, in the order they arrive.</returns>
    IAsyncEnumerable<string> StreamReplyAsync(
        string model,
        IReadOnlyList<Message> messages,
        CancellationToken cancellationToken = default);
}
