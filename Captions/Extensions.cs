#nullable disable

using System.Reflection;
using ABI_RC.Systems.Communications.Audio;
using ABI_RC.Systems.Communications.Audio.Components;
using UnityEngine;

namespace Kafe.Captions;

public static class Extensions
{
    public static AudioSource GetAudioSource(this Comms_AudioTap audioTap)
    {
        PropertyInfo propertyInfo = typeof(Comms_AudioTap).GetProperty("AudioSource",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetProperty);
        if (propertyInfo != null)
        {
            return propertyInfo.GetValue(audioTap) as AudioSource;
        }
        return null;
    }

    public static Comms_AudioProcessor GetProcessor(this Comms_AudioTap audioTap)
    {
        PropertyInfo propertyInfo = typeof(Comms_AudioTap).GetProperty("Processor",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetProperty);
        if (propertyInfo != null)
        {
            return propertyInfo.GetValue(audioTap) as Comms_AudioProcessor;
        }
        return null;
    }

    public static bool? GetStarted(this Comms_AudioTap audioTap)
    {
        PropertyInfo propertyInfo = typeof(Comms_AudioTap).GetProperty("Started",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetProperty);
        if (propertyInfo != null)
        {
            return (bool) propertyInfo.GetValue(audioTap);
        }
        return null;
    }
}
