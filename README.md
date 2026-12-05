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

The window adapts to the active FFXIV color theme and uses the game's Axis font
for interface controls. Its ImGui controls and colors approximate the native
theme rather than reproducing game textures. Chat and translations keep the
Dalamud font for multilingual text. If the game theme or font is unavailable,
the window uses the corresponding Dalamud style or font and logs a warning.
Game theme changes take effect when the game applies them, normally after login.

## Features

- Independently capture and enable speech for Say, Shout, Yell, incoming and
  outgoing tells, party, alliance, free company, linkshells, cross-world
  linkshells, Novice Network, and PvP team chat. Party includes cross-world
  party; each linkshell setting covers all eight slots. Recent captured messages
  remain in memory only. When 50 are stored, or the oldest is over 30 minutes
  old, the oldest 20 are cleared automatically; they can also be cleared manually.
- Speak a message on demand or automatically using an installed Windows voice.
  English speech can expand common gaming and texting abbreviations.
- Translate a selected message or use automatic translation, using either
  LibreTranslate or an OpenAI-compatible chat-completions API.
  Choose English, Japanese, Korean, French, German, Spanish, Chinese, or Portuguese as
  the target language. Your translation provider must support that language.
- Optionally use an AI model to prepare chat text for Windows speech. AI
  prepares text; it does not generate audio.

### Languages and voices

Choose **Preferred spoken language** for chat speech and **Translate to
language** for translation results. Each section offers a gender filter and a
choice of installed Windows voices; **Automatic** picks the first available
matching voice. Availability depends on the voices installed in Windows, so
some languages or genders may not have a voice. Install a compatible Windows
voice, then restart the game to load newly installed voices. Selecting an
unavailable voice shows an error rather than silently switching.
Open **Install and view voice languages** to see the voice languages available
to the current game session, or select a language and region and click **Install
selected language**. Windows requests administrator approval and downloads the
system-wide basic language and text-to-speech features. Availability depends on
Windows and Windows Update; installation errors are shown in the plugin. Restart
the game after installation (and Windows first if prompted). This list describes
enabled speech voices, not all Windows display languages.
Windows feature installation can use significant system resources; avoid
installing during gameplay. If Windows reports error `0x800f081f`, it could not
find the feature files: check Windows Update or try adding the language and its
text-to-speech feature in Windows Settings under **Time & language**.
English offers North American (US and Canada) and UK options, and Spanish offers
Latin American and Spain options, alongside the existing region-neutral choices.
Regional selections filter Windows voices by their reported region; install a
matching voice if none is available. Chinese and Portuguese voices may differ
by region; select the installed voice that matches your preferred variety.
Korean speech also requires an installed Korean Windows voice.

AI translation is asked for the selected regional variety, but results depend on
the model. LibreTranslate supports generic English and Spanish instead: regional
selections send the generic language code and the window warns that regional
wording is not guaranteed. Korean uses the `ko` translation model; the bundled
server downloads it on the next start, which may take additional time. Other
LibreTranslate or AI providers must support the requested language themselves.

Use **Listen to both voices** beside either selector to hear “Welcome to
Eorzea, Warrior of Light” first in your preferred language and then in the
translation language. The preview uses local Windows voices and requires a
matching voice for both selections. Playback errors are shown in the plugin
window. With automatic translation on, translations
of messages that are spoken are also read aloud in the translation voice right
after the original (skipped if the translation is identical). Manual
**Translate** clicks stay text-only.
Chat speech uses the preferred voice, without language detection.

### Chat settings

For each channel, **Capture** controls its inclusion in recent messages and
automatic translation; **Speak** controls automatic TTS for that channel.
Both **Capture** and the master **Speak captured messages** setting must also
be enabled for automatic TTS. For example, turn off **Speak** on Say while
leaving its **Capture** enabled to keep Say available for translation. Manual
**Speak** on a recent message works regardless of its channel's Speak setting.
New channels are not captured by default. Existing Say, incoming-tell, and
party settings retain their previous behavior after upgrading.
**Include sender name in chat speech** is on by default for both automatic and
manual chat speech; turn it off to hear only the message. It does not change
NPC dialogue or send the sender name separately to translation or AI services.

Enable **Speak NPC dialogue (including cutscenes)** to read text from the
standard NPC dialogue window, independently of player-chat capture and the
chat speech toggle. Turn it off to stop NPC speech. This is disabled by
default. **Skip NPC lines the game voice-acts** (on by default) uses the game's
own sound playback to notice voice-acted lines: a voiced line is not spoken, and
NPC speech that already started stops when the game's voice plays. Other NPC
lines start about half a second late so this can be checked. This relies on game
internals that can break after a patch; if so the window says detection is
unavailable and NPC lines may be spoken over voice acting. It is experimental and
needs live in-game verification. Other dialogue displays, such as battle
announcements, are not yet supported.
When AI speech preparation is enabled, NPC text is also sent to the configured
AI service; review the privacy settings before enabling both.

The plugin does not automatically detect the message language for speech.
Spoken messages are queued: each message finishes before the next one starts,
and translations play after their original. **Stop speech** clears the queue. A
new NPC dialogue line replaces an older NPC line that has not finished, but
never interrupts chat. One translation and one AI speech-preparation request
can be in flight at a time; while AI is preparing, up to 20 further chat
messages wait in order and extras are skipped (the window reports this).

## Test that it works

Click **Test chat log** in the AetherVoice window. It adds a "Welcome to Eorzea"
message to the recent-messages list, speaks it with your preferred voice, and
translates it into your **Translate to language** (shown under the message).
The test ignores channel settings, so it checks speech and translation only. If
the test works but real chat is silent, make sure the channel is ticked under
**Chat channels** (nothing is captured by default). If no translation appears,
check that LibreTranslate is downloaded and the local server has finished starting.
The first start can take several minutes while language models download.

## Privacy and setup

For new installations, automatic Windows speech and LibreTranslate translation
are enabled by default, but no chat channels are captured until selected.
Existing saved speech and translation settings remain unchanged. AI features and remote service
access are disabled by default. API requests send message text to the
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
   LibreTranslate**, choose **Translate to language**, and click **Translate** on a
   captured message. Automatic translation can also be enabled. Each captured
   message sent for automatic translation may incur a separate charge.
6. To use AI for speech preparation, enable **Use AI to prepare speech text**,
   choose a **Preferred spoken language**, and click **Speak** on a captured
   message or enable automatic speech. Install a matching Windows voice first.
   The model should preserve the original language; select the appropriate
   voice yourself. **Stop speech** cancels pending speech preparation.

Errors appear in the plugin window. A missing model, inaccessible server, bad
key, rate limit, missing Windows voice, or unsupported response prevents the
operation; the plugin does not silently substitute another provider.
AI output may be incorrect or follow malicious chat instructions despite the
prompt. Review translations before relying on them.

### Set up LibreTranslate instead

To use the bundled local translation server, open the AetherVoice window and
click **Download LibreTranslate**. No
Python install is needed: AetherVoice downloads a private copy of Python and
LibreTranslate into its own plugin folder (about 1 GB in total, several
minutes). When finished, a checkmark and "LibreTranslate downloaded"
appear. The local server starts automatically when the download finishes and
whenever the plugin loads thereafter, including when you log in. The first
start downloads the language models for the supported languages and can take
several minutes. If you stop the server manually, it stays stopped for that
plugin session; use **Start local server** to retry. Startup errors are shown in
the plugin window.

LibreTranslate is free, open-source software by the
[LibreTranslate project](https://libretranslate.com)
([source](https://github.com/LibreTranslate/LibreTranslate)). It is **not
affiliated with or endorsed by BubbaCodes or AetherVoice**.

Leave **Use AI for translation instead of LibreTranslate** off. The default endpoint is
`http://127.0.0.1:5000/translate`; you may enter another compatible server's full `/translate` endpoint.
For a remote service, use HTTPS, enter its API key if required, and enable
**Allow sending chat to a remote translation service**. Select a language and
click **Translate**, or use automatic translation. For new installations,
automatic translation is on by default and starts for any channel you enable.
Turn it off if you do not want captured messages sent to the server.
The bundled server starts only when its default local endpoint is selected and
AI translation is off; custom and AI services must be started separately.

### Gaming lexicon

Every AI request includes the bundled [FFXIV/MMORPG glossary](GamingLexicon.txt) and instructs the model to
use context and preserve uncertain terms. It covers AoE (area of effect), AFK
(away from keyboard), BRB (be right back), GG (good game), PF (Party Finder),
DF (Duty Finder), LB (Limit Break), GCD and oGCD, DoT and HoT, MT and OT, DPS,
wipe, prog, pull, and mechanics. DPS and other terms can have multiple meanings;
the model is asked not to guess. A separate local speech rule expands gaming
and texting abbreviations such as BRB, GG, AFK, AoE, TY (thank you), YW (you're
welcome), NP, LOL, and TTYL, plus common standalone emoticons, for English
speech when enabled; it is not applied to translations.

The AI glossary also identifies common FFXIV character names and chat emoticons
while preserving ambiguous words in context. Local English speech expands
common abbreviations and describes common standalone emoticons when **Expand
common abbreviations and emoticons for English speech** is enabled. English
speech uses an explicit pronunciation for the name **Cid** (like "Sid"),
including in sender names and translated speech; other capitalization such as
the acronym `CID` is left unchanged. This pronunciation does not depend on the
gaming-terms setting, and non-English voices are unchanged. Voice support for
phonetic pronunciations can vary.

For AI translation and speech preparation, the plugin also checks English
player-action and crafting-action names from the installed game data, including
combat, gathering, and crafting actions, and provides matching names as context.
Only matches (up to 20 per message) are sent alongside the existing glossary;
ambiguous words are not automatically assumed to be actions. This follows game
data updates without bundling an action list. Common Samurai terms such as
**Midare Setsugekka**, **Hissatsu: Shinten**, and **Ogi Namikiri** also have
explicit approximate Japanese-style pronunciations for English Windows speech,
even when AI and abbreviation expansion are off. Other skill pronunciations
depend on the selected voice or AI; not every game action has a phonetic override.

Neural audio generation, automatic speech-language detection, in-game editable
glossaries, and chat context-menu translation are not yet implemented. Model
and translation quality depend on the selected provider.
