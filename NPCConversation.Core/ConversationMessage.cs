// -----------------------------------------------------------------------
// <copyright file="ConversationMessage.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NPCConversation.Core;

/// <summary>
/// One line in the conversation history, said by the player or the NPC.
/// </summary>
/// <remarks>
/// Raises <see cref="PropertyChanged"/> so the conversation list on screen
/// updates as an NPC reply streams in chunk by chunk.
/// </remarks>
public sealed class ConversationMessage : INotifyPropertyChanged
{
    private string text;
    private MessageState state;
    private string? error;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConversationMessage"/> class.
    /// </summary>
    /// <param name="speaker">Who said the line.</param>
    /// <param name="text">The starting text. Empty for an NPC reply that has not arrived yet.</param>
    /// <param name="state">The starting state.</param>
    public ConversationMessage(Speaker speaker, string text, MessageState state = MessageState.Complete)
    {
        Speaker = speaker;
        this.text = text;
        this.state = state;
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets who said the line.
    /// </summary>
    public Speaker Speaker { get; }

    /// <summary>
    /// Gets the label shown beside the line in the conversation list: "Player" or "NPC".
    /// </summary>
    public string SpeakerLabel => Speaker == Speaker.Player ? "Player" : "NPC";

    /// <summary>
    /// Gets or sets the text of the line. Grows while an NPC reply streams in.
    /// </summary>
    public string Text
    {
        get => text;
        set => SetField(ref text, value);
    }

    /// <summary>
    /// Gets or sets where the message is in its life cycle.
    /// </summary>
    public MessageState State
    {
        get => state;
        set
        {
            if (SetField(ref state, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    /// <summary>
    /// Gets or sets the reason the reply failed, or <see langword="null"/> when it did not fail.
    /// </summary>
    public string? Error
    {
        get => error;
        set => SetField(ref error, value);
    }

    /// <summary>
    /// Gets a value indicating whether the reply failed. Used to show the error under the message.
    /// </summary>
    public bool HasError => State == MessageState.Error;

    /// <summary>
    /// Adds a streamed chunk to the end of the text.
    /// </summary>
    /// <param name="chunk">The text that just arrived from Ollama.</param>
    public void Append(string chunk) => Text += chunk;

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
