# Document Processing Queue

A simple .NET implementation of the document processing queue from the assignment.

## Files

| File | What it contains |
|---|---|
| `Models.cs` | `Document`, `ProcessDocumentDelegate`, `DocumentEventArgs` and `IDocumentProcessingQueue`, as given in the assignment |
| `DocumentProcessingQueue.cs` | The queue implementation |
| `Program.cs` | A demo: 10 documents, 1 second each, document 4 fails |

## Build and run

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Check it is installed with:

  ```
  dotnet --version
  ```

  The version should start with `10.`.

### Get the code

```
git clone https://github.com/kattasandeep/OpenTextDotnetAssignment.git
cd OpenTextDotnetAssignment
```

### Build

```
dotnet build
```

This restores packages and compiles the project into `bin/Debug/net10.0/`. A successful build ends with
`Build succeeded` and 0 errors.

### Run

```
dotnet run
```

`dotnet run` builds the project first if needed, so you can skip `dotnet build`. The demo takes about 5 seconds
and then exits.

### Expected output

Timestamps will differ. Documents that start or finish in the same millisecond can print in any order.

```
All 10 documents enqueued (Enqueue did not wait).
15:22:39.615  Started   document 1
15:22:39.615  Started   document 2
15:22:39.615  Started   document 3
15:22:40.654  Completed document 1
15:22:40.654  Completed document 2
15:22:40.655  Started   document 4
15:22:40.655  Started   document 5
15:22:40.655  Completed document 3
15:22:40.655  Started   document 6
...
Document 4 failed: file is corrupt
15:22:41.662  Completed document 4
...
15:22:43.681  Completed document 10
Queue stopped.
```

What to look for:

- `Enqueue` returns right away: the "All 10 documents enqueued" line prints before any document finishes.
- No more than 3 documents are in progress at once, and they start in order 1 to 10.
- Document 4 fails, but documents 5 to 10 are still processed.

## How it works

- **Queue:** documents are stored in a `Channel<Document>`, a thread-safe first-in-first-out queue built into .NET.
- **Enqueue:** writes the document into the channel and returns immediately, so the caller is never blocked.
- **StartAsync:** starts **3 background workers** with `Task.Run`. Each worker loops: it takes the next document
  from the channel, raises `DocumentStarted`, runs the processing delegate, then raises `DocumentCompleted`.
- **FIFO:** the channel hands out documents in the order they were added, so they start in FIFO order.
- **At most 3 at a time:** there are only 3 workers, and each one processes one document at a time.
- **Failures:** the delegate call is wrapped in `try/catch`. A failed document is reported, and the worker
  moves on to the next document.
- **Stop:** cancels the workers. A document that is already being processed finishes; no new documents are started.

## Requirement checklist

| Requirement | Where |
|---|---|
| Documents can be submitted at any time | `Enqueue` can be called before or after `StartAsync` |
| Submission does not block the caller | `Enqueue` only writes to the channel |
| Documents are queued before processing | Everything goes through the channel |
| Processing runs asynchronously in the background | Workers run with `Task.Run` |
| Processing starts in FIFO order | The channel is first-in-first-out |
| Multiple documents processed concurrently, maximum 3 | 3 workers |
| Processing logic supplied through a delegate | Passed to the constructor |
| Subscribers notified on start and completion | `DocumentStarted` / `DocumentCompleted` events |
| One failure does not stop the others | `try/catch` around the delegate call |
