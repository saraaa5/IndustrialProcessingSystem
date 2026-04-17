using System.Collections.Generic;
using System.Diagnostics;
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
        private readonly Dictionary<Job, TaskCompletionSource<int>> _pendingJobs = new();
        private readonly HashSet<Guid> _processedJobIds = new();
        private readonly object _locker = new object();
        private readonly Thread[] _workers;
        private volatile bool _isRunning;

        // events
        public event Action<Job, int, double> JobCompleted;
        public event Action<Job, string> JobFailed;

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
                if (_processedJobIds.Contains(job.Id) || _pendingJobs.ContainsKey(job))
                {
                    throw new InvalidOperationException($"job with ID {job.Id} has already been submitted or processed.");
                }

                if (_jobQueue.Count >= _maxQueueSize)
                {
                    throw new InvalidOperationException("queue is full");
                }
                var completion = new TaskCompletionSource<int>();
                _pendingJobs[job] = completion;
                _jobQueue.Enqueue(job);
                return new JobHandle(job.Id, completion.Task);
            }
        }

        public void WorkerLoop()
        {
            Stopwatch sw = new Stopwatch();
            while (_isRunning)
            {
                Job job = _jobQueue.Dequeue();
                if (job != null)
                {
                    int attempts = 0;
                    bool isSuccess = false;
                    while (attempts < 3 && !isSuccess)
                    {
                        attempts++;
                        sw.Restart();
                        try
                        {
                            var task = Task.Run(() => _jobProcessor.Execute(job));
                            if (task.Wait(2000))
                            {
                                int result = task.Result;
                                sw.Stop();

                                FinalizeJob(job, result, sw.Elapsed.TotalMilliseconds);
                                isSuccess = true;
                            }
                            else
                            {
                                throw new TimeoutException("job execution timed out");
                            }
                        }
                        catch (Exception e)
                        {
                            sw.Stop();
                            if (attempts == 3)
                            {
                                HandleJobFailure(job, $"ABORT: {e.InnerException?.Message ?? e.Message}");
                            }
                        }
                    }
                }
            }
        }

        private void FinalizeJob(Job job, int result, double duration)
        {
            lock (_locker)
            {
                if (_pendingJobs.TryGetValue(job, out var completion))
                {
                    completion.SetResult(result);
                    _pendingJobs.Remove(job);
                    _processedJobIds.Add(job.Id);
                }
            }
            JobCompleted?.Invoke(job, result, duration);
        }

        private void HandleJobFailure(Job job, string message)
        {
            lock (_locker)
            {
                if (_pendingJobs.TryGetValue(job, out var completion))
                {
                    completion.SetException(new Exception(message));
                    _pendingJobs.Remove(job);
                }
            }
            JobFailed?.Invoke(job, message);
        }

        public IEnumerable<Job> GetTopJobs(int n)
        {
            lock (_locker)
            {
                return _jobQueue.GetUnorderedItems()
                    .OrderBy(x => x.Priority)
                    .Take(n)
                    .Select(x => x.Element)
                    .ToList();
            }
        }

        public Job GetJob(Guid id)
        {
            lock (_locker)
            {
                return _jobQueue.GetUnorderedItems()
                    .Select(x => x.Element)
                    .FirstOrDefault(j => j.Id == id);
            }
        }
    }
}
