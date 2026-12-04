// -----------------------------------------------------------------------
// <copyright file="ConversationSession.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.ObjectModel;
using System.ComponentModel;
using OllamaSharp.Models.Chat;

namespace NPCConversation.Core;

/// <summary>
/// One conversation between the player and the NPC: the history on screen
/// and the rules for sending the next player line.
/// </summary>
/// <remarks>
/// <para>
/// The session sends the whole history with every request so the model
/// remembers earlier turns. Ollama itself keeps no conversation state.
/// </para>
/// <para>
/// Call <see cref="SendAsync"/> from the UI thread. It deliberately does not use
/// <c>ConfigureAwait(false)</c>, so streamed text is added to
/// <see cref="Messages"/> on the thread that the conversation list is bound to.
/// </para>
/// </remarks>
public sealed class ConversationSession : INotifyPropertyChanged
{
    private readonly INpcChatService chatService;
    private bool isBusy;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConversationSession"/> class.
    /// </summary>
    /// <param name="chatService">The service that produces the NPC's replies.</param>
    public ConversationSession(INpcChatService chatService)
    {
        this.chatService = chatService;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets the conversation so far, oldest first.
    /// </summary>
    public ObservableCollection<ConversationMessage> Messages { get; } = [];

    /// <summary>
    /// Gets a value indicating whether an NPC reply is currently streaming.
    /// Only one reply can be in progress at a time.
    /// </summary>
    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (isBusy != value)
            {
                isBusy = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBusy)));
            }
        }
    }

    /// <summary>
    /// Builds the messages sent to the model from the conversation history.
    /// </summary>
    /// <param name="history">The conversation, oldest first.</param>
    /// <returns>
    /// Player lines as <c>user</c> messages and NPC replies as <c>assistant</c>
    /// messages, in order. Empty NPC replies (for example one that failed before
    /// any text arrived) are left out, because they carry nothing for the model.
    /// </returns>
    public static IReadOnlyList<Message> BuildChatMessages(IEnumerable<ConversationMessage> history)
    {
        return history
            .Where(message => message.Speaker == Speaker.Player || !string.IsNullOrEmpty(message.Text))
            .Select(message => new Message(
                message.Speaker == Speaker.Player ? ChatRole.User : ChatRole.Assistant,
                message.Text))
            .ToList();
    }

    /// <summary>
    /// Decides whether a player line can be sent right now.
    /// </summary>
    /// <param name="model">The model that would answer, or <see langword="null"/> if none is available.</param>
    /// <param name="playerText">The text the developer has typed.</param>
    /// <returns>
    /// <see langword="true"/> when there is text to send, a model to answer it,
    /// and no reply already streaming.
    /// </returns>
    public bool CanSend(string? model, string? playerText) =>
        !IsBusy && !string.IsNullOrWhiteSpace(model) && !string.IsNullOrWhiteSpace(playerText);

    /// <summary>
    /// Adds a player line to the history and streams the NPC's reply into a new message.
    /// </summary>
    /// <param name="model">The model that answers.</param>
    /// <param name="playerText">The player's line. Leading and trailing spaces are removed.</param>
    /// <param name="cancellationToken">Cancels the reply. Text received so far is kept.</param>
    /// <returns>The NPC message that received the reply.</returns>
    /// <exception cref="InvalidOperationException">
    /// <see cref="CanSend"/> is <see langword="false"/> for these arguments.
    /// </exception>
    /// <remarks>
    /// A failed request does not throw. The NPC message keeps any text that
    /// arrived, is marked <see cref="MessageState.Error"/>, and records the reason,
    /// so the developer sees what went wrong without the app crashing.
    /// </remarks>
    public async Task<ConversationMessage> SendAsync(
        string model,
        string playerText,
        CancellationToken cancellationToken = default)
    {
        if (!CanSend(model, playerText))
        {
            throw new InvalidOperationException(
                "A player line needs text and a model, and cannot be sent while a reply is streaming.");
        }

        IsBusy = true;
        Messages.Add(new ConversationMessage(Speaker.Player, playerText.Trim()));

        // Build the request before adding the empty NPC reply, so it is not sent.
        var request = BuildChatMessages(Messages);
        var reply = new ConversationMessage(Speaker.Npc, string.Empty, MessageState.Streaming);
        Messages.Add(reply);

        try
        {
            await foreach (var chunk in chatService.StreamReplyAsync(model, request, cancellationToken))
            {
                reply.Append(chunk);
            }

            reply.State = MessageState.Complete;
        }
        catch (Exception ex)
        {
            reply.Error = ex.Message;
            reply.State = MessageState.Error;
        }
        finally
        {
            IsBusy = false;
        }

        return reply;
    }
}
