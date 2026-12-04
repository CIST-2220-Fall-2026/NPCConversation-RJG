// -----------------------------------------------------------------------
// <copyright file="MainPage.xaml.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

using System.Collections.Specialized;
using System.ComponentModel;
using NPCConversation.Core;

namespace NPCConversation;

/// <summary>
/// The app's single page: the conversation with the NPC and the box where the
/// developer types the player's lines.
/// </summary>
/// <remarks>
/// The conversation rules live in <see cref="ConversationSession"/>; this page
/// only connects them to the controls. In iteration 1 the reply always comes
/// from the first installed model, and there are no stage directions yet.
/// </remarks>
public partial class MainPage : ContentPage
{
    private readonly ConversationSession session;
    private readonly INpcChatService chatService;
    private string? model;
    private bool modelsLoaded;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainPage"/> class.
    /// </summary>
    /// <param name="session">The conversation shown and extended by this page.</param>
    /// <param name="chatService">Used to find which model will answer.</param>
    public MainPage(ConversationSession session, INpcChatService chatService)
    {
        InitializeComponent();
        this.session = session;
        this.chatService = chatService;
        BindingContext = session;

        session.PropertyChanged += OnSessionPropertyChanged;
        session.Messages.CollectionChanged += OnMessagesChanged;
    }

    /// <summary>
    /// Picks the model the first time the page appears. If Ollama cannot be
    /// used, shows why and leaves Send disabled.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (modelsLoaded)
        {
            return;
        }

        modelsLoaded = true;
        try
        {
            var models = await chatService.ListModelsAsync();
            model = models.FirstOrDefault();
            if (model is null)
            {
                ShowProblem("No Ollama models are installed. Run 'ollama pull llama3.2', then restart the app.");
            }
        }
        catch (Exception)
        {
            ShowProblem($"Cannot reach Ollama at {OllamaDefaults.Endpoint}. Is it running? Start it, then restart the app.");
        }

        UpdateSendButton();
        PlayerInput.Focus();
    }

    private async void OnSendRequested(object? sender, EventArgs e)
    {
        var text = PlayerInput.Text;
        if (!session.CanSend(model, text))
        {
            return;
        }

        PlayerInput.Text = string.Empty;

        // SendAsync reports failures on the reply itself, so it does not throw here.
        await session.SendAsync(model!, text);
        PlayerInput.Focus();
    }

    private void OnPlayerInputChanged(object? sender, TextChangedEventArgs e) => UpdateSendButton();

    private void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ConversationSession.IsBusy))
        {
            UpdateSendButton();
        }
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is null)
        {
            return;
        }

        foreach (ConversationMessage message in e.NewItems)
        {
            // Follow a streaming reply as it grows, then stop listening once it is finished.
            if (message.State == MessageState.Streaming)
            {
                message.PropertyChanged += OnStreamingMessageChanged;
            }
        }

        ScrollToLatest();
    }

    private void OnStreamingMessageChanged(object? sender, PropertyChangedEventArgs e)
    {
        var message = (ConversationMessage)sender!;
        if (message.State != MessageState.Streaming)
        {
            message.PropertyChanged -= OnStreamingMessageChanged;
        }

        ScrollToLatest();
    }

    private void ScrollToLatest()
    {
        if (session.Messages.Count > 0)
        {
            ConversationList.ScrollTo(session.Messages.Count - 1, position: ScrollToPosition.End, animate: false);
        }
    }

    private void UpdateSendButton() => SendButton.IsEnabled = session.CanSend(model, PlayerInput.Text);

    private void ShowProblem(string message)
    {
        ProblemLabel.Text = message;
        ProblemLabel.IsVisible = true;
    }
}
