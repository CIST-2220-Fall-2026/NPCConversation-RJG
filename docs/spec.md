# NPC Conversation Tester — MVP Specification

## 1. Purpose

NPC Conversation Tester is a desktop tool for game developers who use a local
[Ollama](https://ollama.com) model to voice non-player characters (NPCs).

The developer writes **stage directions**: the instructions that tell the model
who the NPC is, what it knows, and how it should behave. They then talk to the
NPC as the player would, to check whether the conversation goes the way the game
needs. They can change the stage directions at any time and see the effect on
the next reply.

## 2. Scope

### In scope (MVP)

- One page with three areas: stage directions, conversation history and player input.
- Windows desktop only.
- Ollama running on the same machine at `http://localhost:11434`.
- Choosing a model from those installed in Ollama.
- NPC replies streamed into the history word by word.
- New conversation, stop generating, temperature, retry the last NPC reply, and
  edit an earlier player line.
- Unit tests for the conversation logic.

### Out of scope (MVP)

- Android, iOS and Mac Catalyst builds. The template keeps those targets, but
  nothing is tested on them.
- A remote or configurable Ollama server address in the UI.
- Saving anything between sessions: no stored stage directions, presets,
  transcripts or settings.
- Exporting transcripts.
- NPC names or custom speaker labels.
- Generation settings other than temperature.
- Multiple NPCs or multiple conversations at once.

## 3. Page layout

A single page, `MainPage`, laid out top to bottom:

```
┌──────────────────────────────────────────────────────────────┐
│ Model: [ llama3.2        ▾ ] [↻]   Temperature: [──●──] 0.8 │  Toolbar
├──────────────────────────────────────────────────────────────┤
│ Stage directions                                             │
│ ┌──────────────────────────────────────────────────────────┐ │
│ │ You are Brakka, a grumpy dwarf blacksmith in Ironhold... │ │  Multi-line editor
│ └──────────────────────────────────────────────────────────┘ │
├──────────────────────────────────────────────────────────────┤
│ Conversation                              [New conversation] │
│ ┌──────────────────────────────────────────────────────────┐ │
│ │ Player: Hello there.                            [Edit]   │ │
│ │ NPC:    What do you want? I'm busy.             [Retry]  │ │  Scrolling history
│ │ ...                                                      │ │
│ └──────────────────────────────────────────────────────────┘ │
├──────────────────────────────────────────────────────────────┤
│ [ Say something to the NPC...                 ] [Send/Stop] │  Player input
├──────────────────────────────────────────────────────────────┤
│ Status: Connected to Ollama · 3 models                       │  Status line
└──────────────────────────────────────────────────────────────┘
```

- **Toolbar:** model picker, refresh-models button and temperature slider.
- **Stage directions:** a multi-line text editor that grows with the window. It
  is empty at start-up.
- **Conversation history:** a scrolling list of messages. It scrolls to the
  newest message automatically while a reply streams in.
- **Player input:** a single-line entry and a Send button. Enter sends.
- **Status line:** shows connection state and errors (see section 6).

## 4. Functional requirements

### 4.1 Models

- **FR-1** At start-up the app asks Ollama for its installed models and fills the
  model picker with their names, sorted alphabetically.
- **FR-2** The first model in the list is selected by default.
- **FR-3** The refresh button reloads the list and keeps the current selection
  if that model is still installed.
- **FR-4** If no models are installed, the picker is empty, Send is disabled, and
  the status line tells the developer to pull a model (for example
  `ollama pull llama3.2`).
- **FR-5** The developer can change models at any time between replies. The
  conversation is kept, and the next reply comes from the new model.

### 4.2 Stage directions

- **FR-6** The stage directions are sent to Ollama as the **system message**.
- **FR-7** Every time a request is sent (Send, Retry, or regenerating after an
  edit), the app reads the **current** text of the stage directions editor and
  uses it as the system message. Edits take effect on the next reply. History
  is not cleared.
- **FR-8** Only one system message is ever sent: the current stage directions.
  Earlier versions of the stage directions are not kept in the history.
- **FR-9** If the stage directions are empty or only whitespace, no system
  message is sent.

### 4.3 Sending a player line

- **FR-10** When the developer presses Send or Enter with non-empty input:
  1. The input is added to the history as a **Player** message and the input box is cleared.
  2. An empty **NPC** message is added to the history.
  3. The app sends a streaming chat request to Ollama with: the selected model,
     the temperature, the system message (FR-7 to FR-9), and every Player and
     NPC message in the history, in order, as `user` and `assistant` messages.
  4. Each streamed chunk is appended to the NPC message as it arrives.
- **FR-11** Send is disabled when the input is empty, no model is selected, or a
  reply is streaming.
- **FR-12** While a reply streams, the stage directions, model picker,
  temperature, New conversation, Edit and Retry controls are disabled. The
  Send button becomes **Stop**.

### 4.4 Stop generating

- **FR-13** Pressing Stop cancels the streaming request.
- **FR-14** The text received so far stays in the NPC message and is marked
  *(stopped)*. It is part of the history for later requests. The *(stopped)*
  marker itself is never sent to Ollama.

### 4.5 Temperature

- **FR-15** A slider from 0.0 to 2.0 in steps of 0.1. The default is 0.8, which
  is Ollama's own default. The current value is shown next to the slider.
- **FR-16** The value is sent with each request as the `temperature` option.

### 4.6 New conversation

- **FR-17** New conversation clears all messages from the history. Stage
  directions, model and temperature are kept.
- **FR-18** No confirmation prompt is shown.

### 4.7 Retry the last NPC reply

- **FR-19** A Retry button appears only on the **last** message, and only when
  that message is an NPC reply.
- **FR-20** Retry clears that NPC message's text and streams a new reply to the
  same history, using the current stage directions, model and temperature.

### 4.8 Edit an earlier player line

- **FR-21** Every Player message has an Edit button. Edit switches the message
  to an editable text box with Save and Cancel.
- **FR-22** Save replaces the text of that Player message. **Messages after it
  are kept unchanged**, even if they no longer match the edited line. Nothing is
  regenerated automatically; the developer can use Retry on the last NPC
  message if they want a new reply.
- **FR-23** Cancel discards the edit.
- **FR-24** Saving an empty Player message is not allowed.

## 5. Ollama integration

### 5.1 Versions

| Component | Requirement |
|---|---|
| Ollama server | **0.40.0 or later** (latest stable at the time of writing is 0.40.19, released 26 November 2026). |
| OllamaSharp NuGet package | 5.5.x, pinned in the project file. |

The app only uses long-standing Ollama endpoints (`GET /api/tags` and
streaming `POST /api/chat` with the `temperature` option), so older servers may
work. The minimum is set to the 0.40 line because that is what the MVP is
tested against, and OllamaSharp follows the current Ollama API. The minimum is
documented for testers; the app does not check the server version at runtime.

When implementing, confirm the current OllamaSharp 5.5.x patch release on
NuGet and the latest Ollama release on GitHub, and update this table if either
has moved.

### 5.2 Client

- Use the [OllamaSharp](https://github.com/awaescher/ollamasharp) NuGet package.
- Create one `OllamaApiClient` for `http://localhost:11434`, registered in
  `MauiProgram` for dependency injection.
- **Models:** `ListLocalModelsAsync()`.
- **Chat:** use the low-level `ChatAsync(ChatRequest, CancellationToken)` with
  `Stream = true`, not the stateful `Chat` class. The app builds the full
  message list itself for every request, which is what makes FR-7 (replacing the
  stage directions) and FR-22 (editing history) possible.
  - `Model`: the selected model.
  - `Messages`: optional `ChatRole.System` message with the stage directions,
    then each history message as `ChatRole.User` (Player) or
    `ChatRole.Assistant` (NPC).
  - `Options`: `new RequestOptions { Temperature = <slider value> }`.
- Cancellation (Stop, or closing the app) uses a `CancellationTokenSource` per
  request.

## 6. Errors and status

| Situation | Behaviour |
|---|---|
| Ollama not running at start-up or on refresh | Status line: "Cannot reach Ollama at http://localhost:11434. Is it running?" The picker stays empty and Send is disabled. Refresh retries. |
| Request fails partway through a reply | The partial text stays in the NPC message, marked *(error)*. The status line shows the error message. Retry is available. |
| Selected model was removed from Ollama | The request fails as above; the status line suggests refreshing the model list. |
| Normal | Status line: "Connected to Ollama · N models". |

The app must never crash because of an Ollama error.

## 7. Architecture

The developer chose **code-behind** for the UI, so there is no view model.
To make the conversation rules testable, the logic that does not depend on MAUI
goes into a plain .NET class library.

```
NPCConversation.slnx
├── NPCConversation/              MAUI app (UI, code-behind)
│   ├── MainPage.xaml(.cs)        Layout, event handlers, binds to ConversationSession
│   └── MauiProgram.cs            Registers OllamaApiClient and services
├── NPCConversation.Core/         net10.0 class library, no MAUI dependency
│   ├── ConversationMessage.cs    Speaker (Player/Npc), Text, State (Complete/Streaming/Stopped/Error)
│   ├── ConversationSession.cs    History, add/edit/retry/clear rules, builds the ChatRequest
│   └── INpcChatService.cs        Wraps OllamaSharp: ListModelsAsync, StreamReplyAsync
│       OllamaNpcChatService.cs   Implementation using OllamaApiClient
└── NPCConversation.Core.Tests/   xUnit tests with a fake INpcChatService
```

- `ConversationMessage` implements `INotifyPropertyChanged` so the history list
  updates while text streams in. The history is an `ObservableCollection`.
- Streamed text is appended on the UI thread (`MainThread.BeginInvokeOnMainThread`
  or by awaiting on the UI synchronization context).
- C# files follow the repository documentation standard in `C:\repos\AGENTS.md`:
  XML documentation on types and public or protected members, and this header
  at the top of every authored C# file (not on template-generated or
  third-party code unless it is rewritten):

  ```csharp
  // -----------------------------------------------------------------------
  // <copyright file="FileName.cs" company="Rob Garner">
  // Copyright 2026 (c) Rob Garner. All rights reserved.
  // </copyright>
  // -----------------------------------------------------------------------
  ```

## 8. Tests

Unit tests in `NPCConversation.Core.Tests` cover:

1. The request contains the current stage directions as the only system message, and none when they are blank.
2. Changing the stage directions between turns changes the system message on the next request but leaves the history unchanged.
3. History maps to `user`/`assistant` roles in order.
4. Temperature and model are passed through.
5. Stop keeps the partial text, marks it stopped, and the marker is not sent.
6. Retry replaces only the last NPC message.
7. Editing a Player message changes its text and keeps later messages.
8. Empty player input and empty edits are rejected.
9. New conversation clears history and keeps stage directions, model and temperature.
10. An error from the chat service marks the message as error and does not throw.

UI behaviour is checked by hand against the acceptance criteria below.

## 9. Acceptance criteria

The MVP is done when, on Windows with Ollama 0.40.0 or later running and at least one model installed:

- [ ] The app opens and lists the installed models.
- [ ] Entering stage directions and a player line produces a streamed NPC reply in character.
- [ ] Changing the stage directions mid-conversation changes the NPC's next reply while the earlier history stays visible.
- [ ] Stop cancels a reply and keeps the partial text.
- [ ] Retry produces a new last reply; Edit changes a player line and keeps the rest.
- [ ] New conversation clears the history only.
- [ ] Temperature changes are reflected in replies (low = more repetitive, high = more varied).
- [ ] With Ollama stopped, the app shows a clear message and does not crash.
- [ ] All unit tests pass.

## 10. Delivery plan

The MVP is built in small iterations. Each one ends with an app that builds,
runs and does something new end to end, so problems with Ollama or the UI show
up early instead of at the end.

### 10.1 How each iteration runs

1. **Branch.** Development happens on `dev`. Create one feature branch per
   iteration from `dev`, for example `feature-iter1-basic-chat`. Merge this
   spec into `dev` first so every iteration starts from it.
2. **Build the Core logic and its tests first**, then wire up the page. The
   rules live in `NPCConversation.Core`, so they can be checked without
   launching the app.
3. **Check it.** All unit tests pass, the app builds for Windows, and the
   iteration's requirements (the FR numbers listed below) are checked by hand
   with a real Ollama model.
4. **Merge** the feature branch back into `dev` through a pull request. Keep
   the iteration small enough to review in one sitting.
5. **Update this spec** if a decision changed while building. The spec should
   always describe the app as it is meant to be.

### 10.2 Iterations

| # | Goal | Requirements | Done when |
|---|---|---|---|
| 0 | **Foundations.** Add `NPCConversation.Core` and `NPCConversation.Core.Tests` to the solution, add the OllamaSharp package, register `OllamaApiClient` in `MauiProgram`, and remove the template's counter page content. | Section 7 | The solution builds; one placeholder test passes; the app opens to an empty page. |
| 1 | **Basic chat.** A window that just talks to Ollama: the conversation list with a text input and Send button below it. No stage directions yet. Uses the first installed model with default temperature. Each send includes the earlier turns so Ollama remembers the conversation. | FR-10, FR-11, test 3 | Typing a line and pressing Send shows the line in the list, followed by Ollama's reply streaming in; a follow-up question gets an answer that remembers the earlier turns. |
| 2 | **Stage directions.** Add the stage directions editor above the conversation list and send its current text as the system message. | FR-6 to FR-9, tests 1–2 | Stage directions produce an in-character reply; changing them changes the next reply while the history stays. |
| 3 | **Models and errors.** Model picker, refresh button and status line. Handles Ollama not running, no models, and failed requests. | FR-1 to FR-5, section 6, test 10 | Switching models works; stopping Ollama shows a clear message and the app does not crash. |
| 4 | **Control the reply.** Stop button and temperature slider; controls disabled while a reply streams. | FR-12 to FR-16, tests 4–5 | A reply can be stopped part way and the partial text is kept; temperature is sent with requests. |
| 5 | **Reset and retry.** New conversation button and Retry on the last NPC reply. | FR-17 to FR-20, tests 6, 9 | History clears without losing the stage directions; Retry replaces only the last reply. |
| 6 | **Edit player lines.** Edit, Save and Cancel on Player messages. | FR-21 to FR-24, tests 7–8 | An earlier line can be changed while later messages stay put. |
| 7 | **Polish and sign-off.** Layout and auto-scroll, keyboard behaviour (Enter to send), a short README for testers (installing Ollama 0.40+, pulling a model, running the app). | Section 9 | Every acceptance criterion in section 9 is ticked. |

### 10.3 Why this order

- **Iteration 1 is the smallest app that talks to Ollama.** It proves the
  riskiest technical part, streaming replies from Ollama into a MAUI list,
  before any NPC-specific features are added. If something is wrong with the
  connection or the list, it shows up with the least code involved.
- **Stage directions come next**, on top of a chat that already works. From
  iteration 2 on, the app is useful for real testing of stage directions.
- **Error handling comes second**, before more features, because every later
  iteration is easier to test when failures are visible instead of silent.
- **Stop comes before Retry and Edit**, since those two depend on the
  per-message state (streaming, stopped, error) that Stop introduces.
- **Polish comes last** so layout work is not redone as controls are added.

## 11. Open questions

None at present.
