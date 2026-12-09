// -----------------------------------------------------------------------
// <copyright file="ConversationSessionTests.cs" company="Rob Garner">
// Copyright 2026 (c) Rob Garner. All rights reserved.
// </copyright>
// -----------------------------------------------------------------------

using OllamaSharp.Models.Chat;

namespace NPCConversation.Core.Tests;

/// <summary>
/// Tests for <see cref="ConversationSession"/>: how history is built and sent,
/// and how replies are recorded.
/// </summary>
public class ConversationSessionTests
{
    private const string Model = "test-model";

    /// <summary>
    /// Spec test 3: Player lines become <c>user</c> messages and NPC replies
    /// become <c>assistant</c> messages, in order.
    /// </summary>
    [Fact]
    public void BuildChatMessages_MapsSpeakersToRolesInOrder()
    {
        ConversationMessage[] history =
        [
            new(Speaker.Player, "Hi"),
            new(Speaker.Npc, "Hello"),
            new(Speaker.Player, "Any work?"),
        ];

        var messages = ConversationSession.BuildChatMessages(history);

        Assert.Equal([ChatRole.User, ChatRole.Assistant, ChatRole.User], messages.Select(m => m.Role!.Value));
        Assert.Equal(["Hi", "Hello", "Any work?"], messages.Select(m => m.Content));
    }

    /// <summary>
    /// An NPC reply that failed before any text arrived is not sent, since it
    /// would only show the model an empty answer.
    /// </summary>
    [Fact]
    public void BuildChatMessages_SkipsEmptyNpcReplies()
    {
        ConversationMessage[] history =
        [
            new(Speaker.Player, "Hi"),
            new(Speaker.Npc, string.Empty, MessageState.Error),
            new(Speaker.Player, "Hello?"),
        ];

        var messages = ConversationSession.BuildChatMessages(history);

        Assert.Equal(["Hi", "Hello?"], messages.Select(m => m.Content));
    }

    /// <summary>
    /// Sending adds the player line and an NPC reply built from the streamed chunks.
    /// </summary>
    [Fact]
    public async Task SendAsync_AddsPlayerLineAndStreamedReply()
    {
        var service = new FakeNpcChatService { ReplyChunks = ["Well ", "met."] };
        var session = new ConversationSession(service);

        var reply = await session.SendAsync(Model, "  Hello there  ");

        Assert.Collection(
            session.Messages,
            m =>
            {
                Assert.Equal(Speaker.Player, m.Speaker);
                Assert.Equal("Hello there", m.Text);
            },
            m =>
            {
                Assert.Same(reply, m);
                Assert.Equal(Speaker.Npc, m.Speaker);
                Assert.Equal("Well met.", m.Text);
                Assert.Equal(MessageState.Complete, m.State);
            });
        Assert.False(session.IsBusy);
        Assert.Equal([Model], service.ModelsRequested);
    }

    /// <summary>
    /// Each request carries the earlier turns, so the model remembers the
    /// conversation, but never the empty reply that is about to be filled.
    /// </summary>
    [Fact]
    public async Task SendAsync_SendsEarlierTurnsButNotTheNewEmptyReply()
    {
        var service = new FakeNpcChatService { ReplyChunks = ["Hello"] };
        var session = new ConversationSession(service);

        await session.SendAsync(Model, "Hi");
        await session.SendAsync(Model, "Any work?");

        var second = service.RequestsReceived[1];
        Assert.Equal([ChatRole.User, ChatRole.Assistant, ChatRole.User], second.Select(m => m.Role!.Value));
        Assert.Equal(["Hi", "Hello", "Any work?"], second.Select(m => m.Content));
    }

    /// <summary>
    /// Spec test 8 (send part): blank input, a missing model, or a reply already
    /// streaming all prevent sending.
    /// </summary>
    [Fact]
    public void CanSend_RequiresTextAndModel()
    {
        var session = new ConversationSession(new FakeNpcChatService());

        Assert.True(session.CanSend(Model, "Hi"));
        Assert.False(session.CanSend(Model, "   "));
        Assert.False(session.CanSend(Model, null));
        Assert.False(session.CanSend(null, "Hi"));
        Assert.False(session.CanSend(" ", "Hi"));
    }

    /// <summary>
    /// Sending something <see cref="ConversationSession.CanSend"/> rejects throws
    /// and leaves the history unchanged.
    /// </summary>
    [Fact]
    public async Task SendAsync_RejectsBlankInput()
    {
        var session = new ConversationSession(new FakeNpcChatService());

        await Assert.ThrowsAsync<InvalidOperationException>(() => session.SendAsync(Model, "  "));
        Assert.Empty(session.Messages);
    }

    /// <summary>
    /// Spec test 10: a failure part way through keeps the partial text, marks
    /// the reply as an error with the reason, and does not throw.
    /// </summary>
    [Fact]
    public async Task SendAsync_FailureKeepsPartialTextAndMarksError()
    {
        var service = new FakeNpcChatService
        {
            ReplyChunks = ["Half a "],
            FailAfterChunks = new HttpRequestException("Connection lost"),
        };
        var session = new ConversationSession(service);

        var reply = await session.SendAsync(Model, "Hi");

        Assert.Equal("Half a ", reply.Text);
        Assert.Equal(MessageState.Error, reply.State);
        Assert.True(reply.HasError);
        Assert.Equal("Connection lost", reply.Error);
        Assert.False(session.IsBusy);
    }

    /// <summary>
    /// <see cref="ConversationSession.IsBusy"/> is true while a reply streams,
    /// so the page can disable Send.
    /// </summary>
    [Fact]
    public async Task SendAsync_IsBusyWhileStreaming()
    {
        var service = new FakeNpcChatService { ReplyChunks = ["a", "b"] };
        var session = new ConversationSession(service);
        var busyDuringStream = new List<bool>();
        var canSendDuringStream = new List<bool>();
        session.Messages.CollectionChanged += (_, _) =>
        {
            busyDuringStream.Add(session.IsBusy);
            canSendDuringStream.Add(session.CanSend(Model, "Again"));
        };

        await session.SendAsync(Model, "Hi");

        Assert.NotEmpty(busyDuringStream);
        Assert.All(busyDuringStream, Assert.True);
        Assert.All(canSendDuringStream, Assert.False);
        Assert.False(session.IsBusy);
        Assert.True(session.CanSend(Model, "Again"));
    }
}
