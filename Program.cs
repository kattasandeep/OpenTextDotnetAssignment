// Demo: 10 documents, each taking 1 second to "process". Document 4 fails.

ProcessDocumentDelegate processDocument = async document =>
{
    await Task.Delay(1000); // pretend to do some work

    if (document.Id == 4)
        throw new Exception("file is corrupt");
};

var queue = new DocumentProcessingQueue(processDocument);

queue.DocumentStarted += (sender, e) => Console.WriteLine($"{e.Timestamp:HH:mm:ss.fff}  Started   document {e.DocumentId}");
queue.DocumentCompleted += (sender, e) => Console.WriteLine($"{e.Timestamp:HH:mm:ss.fff}  Completed document {e.DocumentId}");

await queue.StartAsync();

for (int id = 1; id <= 10; id++)
{
    queue.Enqueue(new Document(id, $"invoice-{id}.pdf"));
}
Console.WriteLine("All 10 documents enqueued (Enqueue did not wait).");

// 10 documents, 3 at a time, 1 second each: about 4 seconds of work.
await Task.Delay(5000);

queue.Stop();
Console.WriteLine("Queue stopped.");
