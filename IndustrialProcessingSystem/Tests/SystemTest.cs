using NUnit.Framework;
using IndustrialProcessingSystem.Application.Services;
using IndustrialProcessingSystem.Domain.Models;
using IndustrialProcessingSystem.Domain.Enums;

namespace IndustrialProcessingSystem.Tests
{
    [TestFixture]
    public class SystemTest
    {
        private ProcessingSystem _system;

        [SetUp]
        public void Setup()
        {
            _system = new ProcessingSystem(workerCount: 3, maxQueueSize: 100);
        }

        [Test]
        public async Task HappyPath_ValidJob_TriggersJobCompletedEvent()
        {
            var tcs = new TaskCompletionSource<int>();
            var job = new Job(JobType.Prime, "numbers:10_000,threads:3", 1);
            _system.JobCompleted += (completedJob, result, duration) =>
            {
                if (completedJob.Id == job.Id)
                {
                    tcs.TrySetResult(result);
                }
            };
            _system.Submit(job);
            var result = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(result, Is.GreaterThanOrEqualTo(0), "valid result");
            Console.WriteLine($"pass! job {job.Id} finished with {result}.");
        }

        [Test]
        public async Task FailurePath_TimeoutJob_TriggersJobFailedEvent()
        {
            var tcs = new TaskCompletionSource<string>();
            var job = new Job(JobType.IO, "delay:5_000", 1);
            _system.JobFailed += (failedJob, message) =>
            {
                if (failedJob.Id == job.Id)
                {
                    tcs.TrySetResult(message);
                }
            };

            _system.Submit(job);

            var errorMessage = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That(errorMessage, Does.Contain("ABORT") | Does.Contain("timeout"));
            Console.WriteLine($"pass! catched error: {errorMessage}");
        }

        [Test]
        public async Task Concurrency_MultipleJobs_AreProcessedSuccessfully()
        {
            int numberOfJobs = 10;
            int completedCount = 0;
            var tcs = new TaskCompletionSource<bool>();

            void CheckCompletion()
            {
                int currentCount = Interlocked.Increment(ref completedCount);
                if (currentCount == numberOfJobs)
                {
                    tcs.TrySetResult(true);
                }
            }

            _system.JobCompleted += (j, r, d) => CheckCompletion();
            _system.JobFailed += (j, m) => CheckCompletion();

            for (int i = 0; i < numberOfJobs; i++)
            {
                _system.Submit(new Job(JobType.Prime, (i + 5).ToString(), priority: i));
            }

            bool allDone = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(15));

            Assert.That(allDone, Is.True, "tasks are not finished at the same time.");
            Assert.That(completedCount, Is.EqualTo(numberOfJobs), "we lost some of the jobs.");
            Console.WriteLine($"pass! system processed {numberOfJobs} jobs.");
        }

        [Test]
        public void Submit_WhenQueueIsFull_ThrowsInvalidOperationException()
        {
            var smallSystem = new ProcessingSystem(workerCount: 1, maxQueueSize: 1);
            smallSystem.Submit(new Job(JobType.Prime, "numbers:10_000,threads:3", 1));
            Assert.Throws<InvalidOperationException>(() =>
            {
                for (int i = 0; i < 5; i++)
                {
                    smallSystem.Submit(new Job(JobType.Prime, "numbers:10_000,threads:3", 1));
                }
            });
        }

        [Test]
        public void Idempotency_SameJobTwice_ThrowsException()
        {
            var job = new Job(JobType.Prime, "numbers:10_000,threads:3", 1);
            _system.Submit(job);
            Assert.Throws<InvalidOperationException>(() =>
            {
                _system.Submit(job);
            }, "same job cannot be done 2 times.");
        }

        [Test]
        public void Priority_HigherPriorityJobs_AreProcessedFirst()
        {
            var localSystem = new ProcessingSystem(workerCount: 0, maxQueueSize: 10);

            localSystem.Submit(new Job(JobType.Prime, "numbers:10_000,threads:3", priority: 10));
            localSystem.Submit(new Job(JobType.Prime, "numbers:5_000,threads:3", priority: 1));
            localSystem.Submit(new Job(JobType.Prime, "numbers:20_000,threads:4", priority: 5));

            var topJobs = localSystem.GetTopJobs(3).ToList();

            Assert.That(topJobs[0].Priority, Is.EqualTo(1));
            Assert.That(topJobs[1].Priority, Is.EqualTo(5));
            Assert.That(topJobs[2].Priority, Is.EqualTo(10));
        }

        [Test]
        public void GetJob_ByValidId_ReturnsCorrectJob()
        {
            var localSystem = new ProcessingSystem(workerCount: 0, maxQueueSize: 10);
            var job = new Job(JobType.Prime, "numbers:10_000,threads:3", 1);

            localSystem.Submit(job);
            var retrievedJob = localSystem.GetJob(job.Id);

            Assert.That(retrievedJob, Is.Not.Null);
            Assert.That(retrievedJob.Id, Is.EqualTo(job.Id));
        }

        [Test]
        public void GetTopJobs_ReturnsCorrectNumberOfJobs()
        {
            var localSystem = new ProcessingSystem(workerCount: 0, maxQueueSize: 10);
            for (int i = 0; i < 5; i++)
            {
                localSystem.Submit(new Job(JobType.Prime, "numbers:10_000,threads:3", priority: i));
            }
            var top3 = localSystem.GetTopJobs(3);

            Assert.That(top3.Count(), Is.EqualTo(3));
        }

        [Test]
        public async Task JobHandle_Result_IsReturnedViaTaskCompletionSource()
        {
            var job = new Job(JobType.Prime, "numbers:10_000,threads:3", 1);
            var handle = _system.Submit(job);
            var result = await handle.Result.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(result, Is.GreaterThanOrEqualTo(0), "JobHandle must return valid result.");
        }
    }
}