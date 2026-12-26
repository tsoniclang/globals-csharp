using System;

public static class websocket_lifetime
{
    public static timers_handles.NativeTimer launch(Action callback) => @timers.nativeSetImmediate(callback);
}
