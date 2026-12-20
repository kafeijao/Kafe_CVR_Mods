# Captions (Plugin)

[![Download Latest Captions.dll](../.Resources/DownloadButtonEnabled.svg "Download Latest Captions.dll")](https://github.com/kafeijao/Kafe_CVR_Mods/releases/latest/download/Captions.dll)

Use [whisper.cpp](https://github.com/ggml-org/whisper.cpp) to populate ChatBoxes with player's captions of their voice.
It does its best attempt to translate foreign languages to English, although not very well.

**⚠️NOTE0⚠️:** THIS IS A **PLUGIN**, NOT MOD, IT GOES IN THE `Plugins` folder!

**⚠️NOTE1⚠️:** This plugin is heavy on performance, both GPU, GPU and Memory!

**⚠️NOTE2⚠️:** Is this still very much a rough implementation, expect lack of polish and issues

In the quick menu, you have the Captions settings:

- Enable/Disable the plugin
- Download Whisper models
- Select the current active model
- Control who it should process the voice
- Fine control the audio detection (these are just for testing, they are nor persistent)

In the melon prefs, you have some extra Captions settings:

- Enable Logs
- Change the CPU thread count (currently it uses half of the available system thread count)
- Skip the native binary extraction (not recommended unless you want to provide your own)

## Supported models

You can use any whisper.cpp model from: https://huggingface.co/ggerganov/whisper.cpp/tree/main

The models should be placed in `\UserData\Captions\Models`, that `UserData` folder should be next to the `Mods` folder

I heavily recommend the `ggml-large-v3-turbo.bin` model, it's the best for accuracy while still being fast

## Update Whisper Net

The source, the native binaries, and the Silero model update separately. Keep the native binaries on the same
whisper.net version as the source.

### Source

1. Update [kafeijao's whisper.net fork branch](<https://github.com/kafeijao/whisper.net/tree/main>)
2. Run `git submodule update --remote`

### Native binaries

1. In `Captions.csproj`, uncomment the `Whisper.net.Runtime.Vulkan` package reference and set the version to match
   the source
2. Restore the packages
3. Copy the 5 dlls from `%USERPROFILE%\.nuget\packages\whisper.net.runtime.vulkan\<version>\build\win-x64\` into
   `Resources\whisper.net.binaries\runtimes\vulkan\win-x64\`
4. Comment the package reference out again, otherwise every build copies a `runtimes` folder into `Plugins`

### Silero VAD model

The plugin runs each clip through the embedded Silero model and skips whisper when it finds no speech. To update it,
download the new model into `Resources`, then change the file name in `Captions.csproj` and `VadModelResourceName` in
`Main.cs`. Current model:

```
curl -L -o "Captions/Resources/ggml-silero-v6.2.0.bin" https://huggingface.co/sandrohanea/whisper.net/resolve/v5/vad/ggml-silero-v6.2.0.bin
```

## Credits

- Thanks [Noachi](https://github.com/NoachiCode) for suggesting revisiting this plugin as there was now a faster
  revision of the model (turbo v3). Note to self: I should stop listening to your suggestions as it always ends up in
  pain and misery, it's like a curse
- Thanks [Bono](https://github.com/ddakebono) for suggesting trying becoming a MelonLoader `Plugin` to address broken
  native dll
- <https://github.com/Macoron/whisper.unity>
- <https://github.com/sandrohanea/whisper.net>
