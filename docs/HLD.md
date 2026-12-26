# C# globals

Each js: module uses the Tsonic implementation and checked facts recorded in form.json. C# native files expose global static classes named after their module paths. Nested handle types carry identity. The SDK project compiles only the provider and enables .NET 11 trimming and AOT diagnostics.

## Numbers

Parse whole tokens as on Mojo, using explicit checked radix accumulation and invariant decimal parsing. Invalid input and integer overflow give null. Use System.Math with explicit tie, signed zero and platform power cases. The platform math library determines the last bit of transcendental results.

## Timers

One owner schedules and cancels each registration. A timer thread only posts readiness. A generation invalidates a post on refresh or cancellation. Detach one-shot handles before invocation, release the environment after the final invocation and cancel pending registrations on loop shutdown. A referenced timer keeps the program loop alive through SynchronizationContext.OperationStarted and OperationCompleted. The loop supplies its end token through IServiceProvider.

## Console and encodings

Console state belongs to the program thread. Use the .NET stack for traces and Stopwatch for elapsed time. The URI parser remains portable. Use .NET for encoding base64 and check the two decoding alphabets separately because only ordinary base64 accepts whitespace and optional padding.
