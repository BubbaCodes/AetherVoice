# AetherVoice

A work-in-progress Dalamud API 15 plugin for FFXIV chat speech and translation.
Use `/aethervoice` to open it. This is an early-access plugin; live FFXIV
testing is still needed.

![AetherVoice plugin icon](icon.png)

## Install in-game

1. In FFXIV with Dalamud, enter `/xlsettings` and open **Experimental**.
2. Under **Custom Plugin Repositories**, add:
   `https://raw.githubusercontent.com/BubbaCodes/AetherVoice/main/repo.json`
3. Click **+**, enable the repository, and click **Save and Close**.
4. Enter `/xlplugins`, find **AetherVoice**, and click **Install**.
5. Enter `/aethervoice` to configure the plugin.

## Features

- Opt in to capture party, say, or incoming tell messages. Recent messages
  remain in memory only, limited to 50, and can be cleared.
- Speak a message on demand or automatically using an installed Windows voice.
  English speech can expand a small set of common gaming abbreviations.
- Translate a selected message or opt into automatic translation, using either
  LibreTranslate or an OpenAI-compatible chat-completions API.
  Choose English, Japanese, French, German, or Spanish as the target language.
- Optionally use an AI model to prepare chat text for Windows speech. AI
  prepares text; it does not generate audio or automatically speak translations.

Install the corresponding Windows speech voice for the desired speech language.
The plugin does not automatically detect the message language for speech.
Rapid automatic speech interrupts the previous message. One translation and one
AI speech-preparation request can be in flight at a time; additional requests
of the same kind are not queued and the window reports this.

## Privacy and setup

Chat capture, automatic speech, automatic translation, AI features, and remote
service access are disabled by default. API requests send message text to the
configured server. The plugin does not include sender names separately, but
messages themselves may contain names or other private information. Check the
service's privacy policy and pricing before enabling it, especially for tells.
Loopback servers receive the text locally, but may themselves forward it.
Results are not posted to game chat.

API keys are kept only in memory and must be entered again after restarting or
reloading the plugin. Never put keys in the endpoint URL, screenshots, logs,
or shared configuration. Remote endpoints require HTTPS and explicit consent;
loopback endpoints may use HTTP. Requests do not follow redirects. Endpoint
URLs cannot contain credentials, query strings, or fragments.

### Set up OpenAI-compatible AI

1. Install the plugin as described above, start FFXIV with Dalamud, and open
   `/aethervoice`. Opt in to at least one chat channel.
2. Choose a provider supporting **non-streaming OpenAI-compatible Chat
   Completions**, and find its exact chat-completions endpoint and model ID.
   The plugin sends `model` and `messages` and expects
   `choices[0].message.content` as text. It does not support every provider's
   proprietary API or models that require other request parameters.
3. For a local server, start your chosen OpenAI-compatible server and load a
   suitable multilingual model. The default endpoint is
   `http://127.0.0.1:1234/v1/chat/completions`; change the port or path to
   match your server. Enter the server's exact model ID in **AI model ID**.
   Enter a key in **AI API key** only if the server requires one.
4. For a remote provider, create an API key in that provider's account and
   check its pricing and available models. Enter the complete HTTPS
   chat-completions URL, the exact model ID, and the key. For OpenAI, the URL
   is `https://api.openai.com/v1/chat/completions`; select a model your account
   can access that supports Chat Completions. Check **Allow sending chat to a
   remote AI service** only after reviewing the privacy implications.
5. To translate using the model, enable **Use AI for translation instead of
   LibreTranslate**, choose **Translate to**, and click **Translate** on a
   captured message. Optionally enable automatic translation. Each captured
   message sent for automatic translation may incur a separate charge.
6. To use AI for speech preparation, enable **Use AI to prepare speech text**,
   choose a Windows **Speech language**, and click **Speak** on a captured
   message or enable automatic speech. Install a matching Windows voice first.
   The model should preserve the original language; select the appropriate
   voice yourself. **Stop speech** cancels pending speech preparation.

Errors appear in the plugin window. A missing model, inaccessible server, bad
key, rate limit, missing Windows voice, or unsupported response prevents the
operation; the plugin does not silently substitute another provider.
AI output may be incorrect or follow malicious chat instructions despite the
prompt. Review translations before relying on them.

### Set up LibreTranslate instead

Leave **Use AI for translation instead of LibreTranslate** off. Run a compatible
server and enter its full `/translate` endpoint (default
`http://127.0.0.1:5000/translate`). Install the language models on that server.
For a remote service, use HTTPS, enter its API key if required, and enable
**Allow sending chat to a remote translation service**. Select a language and
click **Translate**, or opt into automatic translation.

### Gaming lexicon

Every AI request includes an FFXIV/gaming glossary and instructs the model to
use context and preserve uncertain terms. It covers AoE (area of effect), AFK
(away from keyboard), BRB (be right back), GG (good game), PF (Party Finder),
DF (Duty Finder), LB (Limit Break), GCD and oGCD, DoT and HoT, MT and OT, DPS,
wipe, prog, pull, and mechanics. DPS and other terms can have multiple meanings;
the model is asked not to guess. A separate local pronunciation rule expands
only BRB, GG, AFK, and AoE for English speech when enabled; it is not applied
to translations.

Neural audio generation, automatic speech-language detection, editable
glossaries, and chat context-menu translation are not yet implemented. Model
and translation quality depend on the selected provider.

## Build

Install .NET 10 and the Dalamud development environment, then run `dotnet build`.
Load the generated `bin\Debug\AetherVoice.dll` through Dalamud's dev-plugin
settings. Live FFXIV testing is still required.

Run the focused checks with `dotnet test AetherVoice.Tests\AetherVoice.Tests.csproj`.
