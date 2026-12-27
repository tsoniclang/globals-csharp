namespace tsonic.globals_csharp;
using System;

public static class websocket_lifetime
{
    public static timers_handles.NativeTimer launch(Action callback) => new(callback, 0, false, retain: true);
}
