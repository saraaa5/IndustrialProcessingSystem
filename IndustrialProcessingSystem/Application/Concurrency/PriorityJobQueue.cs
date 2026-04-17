using IndustrialProcessingSystem.Domain.Models;

namespace IndustrialProcessingSystem.Application.Concurrency
{
    public class PriorityJobQueue
    {
        private PriorityQueue<Job, int> _priorityQueue = new PriorityQueue<Job, int>();
        private static readonly object _locker = new object();

        // size of queue
        public int Count
        {
            get { lock (_locker) { return _priorityQueue.Count;
                }
            }
        }

        public void Enqueue(Job job)
        {
            lock (_locker)
            {
                _priorityQueue.Enqueue(job, job.Priority);
            }
        }

        public Job Dequeue()
        {
            lock (_locker)
            {
                if (_priorityQueue.Count > 0)
                {
                    return _priorityQueue.Dequeue();
                }
                return null;
            }
        }

        public IEnumerable<(Job Element, int Priority)> GetUnorderedItems()
        {
            lock (_locker)
            {
                return _priorityQueue.UnorderedItems.ToList(); // we make snapshot of our current state 
                // if someone tries to read while queue is chaging
            }
        }
    }
}
