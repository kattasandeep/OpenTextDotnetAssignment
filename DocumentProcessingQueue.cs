using System.Threading.Channels;

public class DocumentProcessingQueue : IDocumentProcessingQueue
{
    // At most 3 documents are processed at the same time.
    private const int MaxConcurrency = 3;

    // The queue. A Channel is a thread-safe, first-in-first-out queue
    // that background workers can wait on asynchronously.
    private readonly Channel<Document> _queue = Channel.CreateUnbounded<Document>();

    // The processing logic, supplied by whoever creates the queue.
    private readonly ProcessDocumentDelegate _processDocument;

    // Used by Stop() to tell the workers to stop.
    private readonly CancellationTokenSource _stopSignal = new();

    public event EventHandler<DocumentEventArgs>? DocumentStarted;
    public event EventHandler<DocumentEventArgs>? DocumentCompleted;

    public DocumentProcessingQueue(ProcessDocumentDelegate processDocument)
    {
        _processDocument = processDocument;
    }

    // Adds the document to the queue and returns immediately (does not wait for processing).
    public void Enqueue(Document document)
    {
        _queue.Writer.TryWrite(document);
    }

    // Starts 3 background workers. Each worker takes the next document from the queue,
    // so documents start in the order they were added (FIFO), and no more than 3 run at once.
    public Task StartAsync()
    {
        for (int i = 0; i < MaxConcurrency; i++)
        {
            Task.Run(() => WorkerAsync());
        }

        return Task.CompletedTask;
    }

    // Stops the workers. A document that is already being processed is allowed to finish.
    public void Stop()
    {
        _stopSignal.Cancel();
    }

    private async Task WorkerAsync()
    {
        try
        {
            // Waits for the next document, processes it, then waits for the next one, until Stop() is called.
            await foreach (Document document in _queue.Reader.ReadAllAsync(_stopSignal.Token))
            {
                DocumentStarted?.Invoke(this, new DocumentEventArgs { DocumentId = document.Id, Timestamp = DateTime.Now });

                try
                {
                    await _processDocument(document);
                }
                catch (Exception ex)
                {
                    // A failed document must not stop the others: report it and carry on.
                    Console.WriteLine($"Document {document.Id} failed: {ex.Message}");
                }

                DocumentCompleted?.Invoke(this, new DocumentEventArgs { DocumentId = document.Id, Timestamp = DateTime.Now });
            }
        }
        catch (OperationCanceledException)
        {
            // Stop() was called: the worker simply ends.
        }
    }
}
