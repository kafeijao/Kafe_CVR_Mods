using System.Collections.Concurrent;
using CustomWebSocketSharp;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace Kafe.LoggerPlusPlus;

public class LoggerPlusPlus : MelonPlugin {

    internal static MelonLogger.Instance Logger { get; set; }

    private static readonly ConcurrentQueue<(LogType logType, string msg, Exception ex)> LOGQueue =
        new ConcurrentQueue<(LogType logType, string msg, Exception ex)>();

    private static Thread _mainThread;

    /// <summary>
    /// Message of the last exception Unity logged on this thread
    /// </summary>
    [ThreadStatic] private static string _exceptionMessage;

    /// <summary>
    /// Stack trace of the last exception Unity logged on this thread, with the IL offsets Unity strips later
    /// </summary>
    [ThreadStatic] private static string _exceptionStackTrace;

    public override void OnPreInitialization()
    {
        Logger = LoggerInstance;
    }

    public override void OnApplicationEarlyStart()
    {
        _mainThread = Thread.CurrentThread;

        ModConfig.InitializeMelonPrefs();

        var defaultStackLogTypeError = Application.GetStackTraceLogType(LogType.Error);
        if (ModConfig.MeFullStackForErrors.Value) Application.SetStackTraceLogType(LogType.Error, StackTraceLogType.Full);
        ModConfig.MeFullStackForErrors.OnEntryValueChanged.Subscribe((_, newValue) =>
        {
            Application.SetStackTraceLogType(LogType.Error, newValue ? StackTraceLogType.Full : defaultStackLogTypeError);
        });

        var defaultStackLogTypeAssert = Application.GetStackTraceLogType(LogType.Assert);
        if (ModConfig.MeFullStackForAsserts.Value) Application.SetStackTraceLogType(LogType.Assert, StackTraceLogType.Full);
        ModConfig.MeFullStackForAsserts.OnEntryValueChanged.Subscribe((_, newValue) =>
        {
            Application.SetStackTraceLogType(LogType.Assert, newValue ? StackTraceLogType.Full : defaultStackLogTypeAssert);
        });

        var defaultStackLogTypeException = Application.GetStackTraceLogType(LogType.Exception);
        if (ModConfig.MeFullStackForExceptions.Value) Application.SetStackTraceLogType(LogType.Exception, StackTraceLogType.Full);
        ModConfig.MeFullStackForExceptions.OnEntryValueChanged.Subscribe((_, newValue) =>
        {
            Application.SetStackTraceLogType(LogType.Exception, newValue ? StackTraceLogType.Full : defaultStackLogTypeException);
        });

        var defaultStackLogTypeWarning = Application.GetStackTraceLogType(LogType.Warning);
        if (ModConfig.MeFullStackForWarnings.Value) Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.Full);
        ModConfig.MeFullStackForWarnings.OnEntryValueChanged.Subscribe((_, newValue) =>
        {
            Application.SetStackTraceLogType(LogType.Warning, newValue ? StackTraceLogType.Full : defaultStackLogTypeWarning);
        });

        var defaultStackLogTypeLog = Application.GetStackTraceLogType(LogType.Log);
        if (ModConfig.MeFullStackForLogs.Value) Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.Full);
        ModConfig.MeFullStackForLogs.OnEntryValueChanged.Subscribe((_, newValue) =>
        {
            Application.SetStackTraceLogType(LogType.Log, newValue ? StackTraceLogType.Full : defaultStackLogTypeLog);
        });

        Application.logMessageReceived += LogMessageReceived;
        Application.logMessageReceivedThreaded += LogMessageReceived;

        HarmonyInstance.Patch(
            AccessTools.Method(AccessTools.TypeByName("DebugLogHandler"), "Internal_Log", new[] {
                typeof(LogType),
                typeof(LogOption),
                typeof(string),
                typeof(UnityEngine.Object)
            }),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(LoggerPlusPlus), nameof(InternalLog)))
        );

        // Unity's native side calls this for every exception it logs, including the ones it catches itself
        HarmonyInstance.Patch(
            AccessTools.Method(typeof(StackTraceUtility), "ExtractStringFromExceptionInternal"),
            postfix: new HarmonyMethod(AccessTools.Method(typeof(LoggerPlusPlus), nameof(ExtractStringFromExceptionPostfix)))
        );
    }

    public override void OnUpdate()
    {
        FlushQueue();
        RateLimitedLogger.ReportHiddenRepeats(false);
    }

    public override void OnApplicationQuit()
    {
        // Write everything left before the game closes
        RateLimitedLogger.ReportHiddenRepeats(true);
        FlushQueue();
    }

    /// <summary>
    /// Writes the logs waiting in the queue. Only call it from the main thread
    /// </summary>
    private static void FlushQueue()
    {
        while (LOGQueue.TryDequeue(out (LogType logType, string msg, Exception ex) log))
        {
            ActualActualLogMessage(log);
        }
    }

    /// <summary>
    /// Writes the log right away on the main thread, otherwise queues it for the next update
    /// </summary>
    private static void WriteOrQueue(LogType type, string message, Exception exception)
    {
        // Log stuff in main thread because it was sometimes causing native crashes when called outside of main thread
        if (Thread.CurrentThread != _mainThread)
        {
            LOGQueue.Enqueue((type, message, exception));
            return;
        }

        // Write the queued logs first so they stay in order
        FlushQueue();
        ActualActualLogMessage((type, message, exception));
    }

    private static void ActualActualLogMessage((LogType logType, string msg, Exception ex) log)
    {
        switch (log.logType)
        {
            case LogType.Error:
            case LogType.Assert:
            case LogType.Exception:
                if (log.ex == null)
                    Logger.Error(log.msg);
                else
                    Logger.Error(log.msg, log.ex);
                break;
            case LogType.Warning:
                if (log.ex == null)
                    Logger.Warning(log.msg);
                else
                    Logger.Warning(log.msg, log.ex);
                break;
            case LogType.Log:
            default:
                if (log.ex == null)
                    Logger.Msg(log.msg);
                else
                    Logger.Msg(log.msg, log.ex);
                break;
        }
    }

    /// <summary>
    /// Filters and formats the log, then writes it. Returns false when the settings hide it
    /// </summary>
    private static bool ActualLogMessage(ref LogType type, ref string message, bool isStackTrace, Exception exception)
    {

        if (string.IsNullOrEmpty(message))
        {
            message = "<null or empty>";
        }

        // Check if it's a spam log
        if (LogParser.IsSpamMessage(message))
        {
            if (!ModConfig.MeShowSpamMessages.Value) return false;
        }
        // Check if it's a useless log
        else if (LogParser.IsUselessMessage(message))
        {
            if (!ModConfig.MeShowUselessMessages.Value) return false;
        }
        // Check Cohtml logs
        else if (LogParser.TryParseCohtml(ref message, ref type))
        {
            if (!ModConfig.MeShowCohtmlInfo.Value && type == LogType.Log) return false;
            if (!ModConfig.MeShowCohtmlWarning.Value && type == LogType.Warning) return false;
            if (!ModConfig.MeShowCohtmlError.Value && type is LogType.Error or LogType.Assert) return false;
        }
        // Check Missing Scripts logs
        else if (LogParser.TryParseMissingScript(ref message))
        {
            if (!ModConfig.MeShowMissingScripts.Value) return false;
        }
        // Check CVR Game logs
        else if (LogParser.TryParseGame(ref message, ref type))
        {
            if (!ModConfig.MeShowCVRInfo.Value && type == LogType.Log) return false;
            if (!ModConfig.MeShowCVRWarning.Value && type == LogType.Warning) return false;
            if (!ModConfig.MeShowCVRError.Value && type is LogType.Error) return false;
        }
        // Check AV Pro logs
        else if (LogParser.IsAvPro(message))
        {
            if (!ModConfig.MeShowAvPro.Value) return false;
        }
        // Check Stack Traces
        else if (isStackTrace)
        {
            if (!ModConfig.MeShowStackTraces.Value) return false;
        }
        // Check Unknown logs
        else
        {
            if (!ModConfig.MeShowUnknownInfo.Value) return false;
            if (!ModConfig.MeShowUnknownWarning.Value) return false;
            if (!ModConfig.MeShowUnknownError.Value) return false;
        }

        try
        {
            WriteOrQueue(type, message, exception);
        }
        catch (Exception e)
        {
            Logger.Error("Error while trying to write the log...", e);
        }
        return true;
    }

    private static class RateLimitedLogger
    {

        /// <summary>
        /// A message that was shown recently, and how many copies of it were hidden since
        /// </summary>
        private class ShownMessage
        {
            /// <summary>
            /// When the message was last shown
            /// </summary>
            public DateTime LastShown;

            /// <summary>
            /// How many copies arrived inside the rate limit and were hidden
            /// </summary>
            public int HiddenCopies;

            /// <summary>
            /// Log type the message was shown with
            /// </summary>
            public LogType Type;

            /// <summary>
            /// First line of the message as it was shown. Null when the settings hid it
            /// </summary>
            public string FirstLine;
        }

        /// <summary>
        /// Recently seen messages, by their text before formatting
        /// </summary>
        private static readonly Dictionary<string, ShownMessage> ShownMessages = new();

        /// <summary>
        /// Guards ShownMessages, since logs arrive from any thread
        /// </summary>
        private static readonly object ShownMessagesLock = new();

        private static readonly TimeSpan RateLimit = TimeSpan.FromSeconds(5);

        /// <summary>
        /// When ReportHiddenRepeats last went through the messages
        /// </summary>
        private static DateTime _lastRepeatsCheck = DateTime.UtcNow;

        public static void Log(string message, LogType type, bool isStacktrace, Exception exception)
        {
            if (!ModConfig.MeEnable.Value) return;

            var now = DateTime.UtcNow;
            ShownMessage previous;
            var shown = new ShownMessage { LastShown = now };
            lock (ShownMessagesLock)
            {
                // Hide copies that arrive within the rate limit of the last time it was shown
                if (ShownMessages.TryGetValue(message, out previous) && now - previous.LastShown < RateLimit)
                {
                    previous.HiddenCopies++;
                    return;
                }
                ShownMessages[message] = shown;
            }

            // Report the copies hidden since the last time it was shown, before showing it again
            if (previous != null) ReportHiddenCopies(previous);

            if (!ActualLogMessage(ref type, ref message, isStacktrace, exception)) return;
            shown.Type = type;
            shown.FirstLine = message.Split(new[] { '\n' }, 2)[0];
        }

        /// <summary>
        /// Reports the hidden copies of messages whose rate limit ended, and forgets those messages
        /// </summary>
        public static void ReportHiddenRepeats(bool includeRecent)
        {
            var now = DateTime.UtcNow;
            var expired = new List<ShownMessage>();
            lock (ShownMessagesLock)
            {
                if (!includeRecent && now - _lastRepeatsCheck < RateLimit) return;
                _lastRepeatsCheck = now;

                foreach (var key in ShownMessages.Keys.ToList())
                {
                    var shown = ShownMessages[key];
                    if (!includeRecent && now - shown.LastShown < RateLimit) continue;
                    ShownMessages.Remove(key);
                    expired.Add(shown);
                }
            }

            foreach (var shown in expired) ReportHiddenCopies(shown);
        }

        /// <summary>
        /// Writes how many copies of a message were hidden, if any
        /// </summary>
        private static void ReportHiddenCopies(ShownMessage shown)
        {
            // Settings hid the original too, so keep its copies hidden
            if (shown.HiddenCopies == 0 || shown.FirstLine == null) return;
            WriteOrQueue(shown.Type, $"Repeated {shown.HiddenCopies} more times: {shown.FirstLine}", null);
        }
    }

    private static void LogMessageReceived(string condition, string stackTrace, LogType type)
    {
        try
        {
            // Unity strips the IL offsets from exception stack traces, use the unedited one when it belongs to this log
            // Exceptions that were never thrown have no trace of their own, so the text starts with an empty line
            if (type == LogType.Exception && condition == _exceptionMessage) stackTrace = _exceptionStackTrace.TrimStart('\n');
            RateLimitedLogger.Log($"{condition}{(stackTrace.IsNullOrEmpty() ? "" : $"\n{stackTrace}")}", type, false, null);
        }
        catch (Exception e)
        {
            Logger.Error(e);
        }
    }

    private static void InternalLog(LogType level, LogOption options, string msg, UnityEngine.Object obj)
    {
        try
        {
            RateLimitedLogger.Log($"{msg}{(obj == null || obj.ToString().IsNullOrEmpty() ? "" : $"\n{obj}")}", level, false, null);
        }
        catch (Exception e)
        {
            Logger.Error(e);
        }
    }

    /// <summary>
    /// Keeps the exception text Unity is about to log, before Unity strips its IL offsets
    /// </summary>
    private static void ExtractStringFromExceptionPostfix(ref string message, ref string stackTrace)
    {
        // Runs inside Unity's native logging, so only store the strings and never throw or log from here
        _exceptionMessage = message;
        _exceptionStackTrace = stackTrace;
    }
}
