using IndustrialProcessingSystem.Application.Concurrency;
using IndustrialProcessingSystem.Domain.Models;

namespace IndustrialProcessingSystem.Application.Services
{
    public class ProcessingSystem
    {
        private readonly int _maxQueueSize;
        private readonly int _workerCount;
        private readonly PriorityJobQueue _jobQueue;
        private readonly JobProcessor _jobProcessor;
        private readonly Dictionary<Guid, TaskCompletionSource<int>> _pendingJobs = new();
        private readonly HashSet<Guid> _processedJobIds = new();
        private readonly object _locker = new object();
        private readonly Thread[] _workers;
        private volatile bool _isRunning;

        // events
        public event Action<Guid, int> JobCompleted;
        public event Action<Guid, string> JobFailed;

        public ProcessingSystem(int workerCount, int maxQueueSize)
        {
            _workerCount = workerCount;
            _maxQueueSize = maxQueueSize;
            _jobQueue = new PriorityJobQueue();
            _jobProcessor = new JobProcessor();

            _workers = new Thread[workerCount];
            StartWorkers();
        }

        private void StartWorkers()
        {
            _isRunning = true;

            for (int i = 0; i < _workerCount; i++)
            {
                Thread t = new Thread(WorkerLoop)
                {
                    Name = $"worker {i}",
                    IsBackground = true
                };
                _workers[i] = t;
                t.Start();
            }
        }

        public JobHandle Submit(Job job)
        {
            lock (_locker)
            {
                if (_jobQueue.Count >= _maxQueueSize)
                {
                    throw new InvalidOperationException("queue is full");
                }
                var completion = new TaskCompletionSource<int>();
                _pendingJobs[job.Id] = completion;
                _jobQueue.Enqueue(job);
                return new JobHandle(job.Id, completion.Task);
            }
        }

        public void WorkerLoop()
        {
            while (_isRunning)
            {
                Job job = _jobQueue.Dequeue();
                if (job != null)
                {
                    try
                    {
                        int result = _jobProcessor.Execute(job);
                        lock (_locker)
                        {
                            if (_pendingJobs.TryGetValue(job.Id, out var completion))
                            {
                                completion.SetResult(result);
                                _pendingJobs.Remove(job.Id);
                            }
                        }
                        JobCompleted?.Invoke(job.Id, result);
                    }
                    catch (Exception e)
                    {
                        lock (_locker)
                        {
                            if (_pendingJobs.TryGetValue(job.Id, out var completion))
                            {
                                completion.SetException(e);
                                _pendingJobs.Remove(job.Id);
                            }
                            JobFailed?.Invoke(job.Id, e.Message);
                        }
                    }
                }
            }
        }
    }
}
