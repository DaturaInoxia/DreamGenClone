using System.Collections.Concurrent;
using DreamGenClone.Application.Processing;
using DreamGenClone.Domain.Processing;
using DreamGenClone.Web.Application.BackgroundJobs;

namespace DreamGenClone.SessionHarness;

internal sealed record SuppressedJobRecord(string JobType, int PayloadSize);

/// <summary>Thread-safe log of media jobs the harness suppressed (recorded, then completed without running).</summary>
internal sealed class SuppressedJobLog
{
    private readonly ConcurrentQueue<SuppressedJobRecord> _records = new();

    internal void Record(string jobType, int payloadSize) => _records.Enqueue(new SuppressedJobRecord(jobType, payloadSize));

    internal IReadOnlyList<SuppressedJobRecord> Snapshot() => _records.ToList();
}

/// <summary>
/// Replaces a media job handler in the harness host: records the job type + payload size and completes without doing
/// any real work (no image/video rendering, no RunPod/ComfyUI calls). Implements both lanes' contracts so the generic
/// queue and the durable lane both stay wired; only the media work is a no-op.
/// </summary>
internal sealed class HarnessSuppressedJobHandler : IBackgroundJobHandler, IDurableBackgroundJobHandler
{
    private readonly string _jobType;
    private readonly SuppressedJobLog _log;

    internal HarnessSuppressedJobHandler(string jobType, SuppressedJobLog log)
    {
        _jobType = jobType;
        _log = log;
    }

    public string JobType => _jobType;

    public Task HandleAsync(BackgroundJobEnvelope job, CancellationToken cancellationToken)
    {
        _log.Record(job.JobType, job.PayloadJson?.Length ?? 0);
        return Task.CompletedTask;
    }

    public Task HandleAsync(DurableBackgroundJob job, CancellationToken cancellationToken)
    {
        _log.Record(job.JobType, job.PayloadJson?.Length ?? 0);
        return Task.CompletedTask;
    }
}
