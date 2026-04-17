# Industrial Processing System

A robust, thread-safe C# library designed for asynchronous industrial job processing. This system implements a priority-based execution model with support for fault tolerance, real-time reporting, and automated testing.

## 🚀 Features

* **Priority-Based Execution:** Uses a custom `PriorityJobQueue` to ensure critical tasks are processed first.
* **Thread-Safety:** Fully synchronized access to shared resources using `lock` mechanisms and thread-safe collections.
* **Fault Tolerance:** Implements a retry policy (3 attempts) and execution timeouts to prevent system blocking.
* **Asynchronous API:** Utilizes `TaskCompletionSource` and `Task`-based patterns to provide non-blocking `JobHandle` results.
* **Event-Driven Monitoring:** Real-time feedback via `JobCompleted` and `JobFailed` events.
* **XML Configuration:** System parameters (worker count, queue size) and initial job loads are managed via `SystemConfig.xml`.
* **Automated Reporting:** Periodically generates XML reports and maintains a persistent system log.

## 🏗️ Architecture

The system is built on the **Single Responsibility Principle (SRP)**, separating resource management from execution logic:

1.  **`ProcessingSystem`**: Manages the worker thread pool, job queuing, and lifecycle events.
2.  **`JobProcessor`**: Contains the core logic for different job types (`Prime` number calculation and `IO` simulation).
3.  **`PriorityJobQueue`**: A thread-safe wrapper around a priority-based collection.

## 📂 Output & Logging

The system automatically generates logs and reports to track execution and system health. These files are located in the application's execution directory (typically `bin/Debug/netX.X/`):

* **`SystemLog.txt`**: A persistent text log that records every job's lifecycle (Submission, Start, Completion, or Failure) and system errors.
* **`SystemReport.xml`**: A structured XML report generated periodically (every 60 seconds) by the `ReportManager`. It provides a snapshot of processed jobs and current system metrics.
* **Console Output**: Real-time feedback showing job IDs, execution times, and failure messages.

## 🧪 Testing
The project includes a comprehensive NUnit test suite covering:

* Happy Path: Validates successful job completion.

* Failure Path: Tests timeouts and the 3-attempt retry logic.

* Concurrency: Stress tests the system with multiple simultaneous job submissions.

* Idempotency: Ensures the same Job ID cannot be processed twice.

* Priority Logic: Verifies that the queue correctly reorders jobs based on priority.

Tests are time-independent, using TaskCompletionSource for synchronization instead of Thread.Sleep.

## 🛠️ Installation & Setup

1. Clone the repository.
2. Ensure you have the **.NET SDK** installed.
3. Place your configuration in `SystemConfig.xml` in the project's output directory:
```xml
<SystemConfig>
    <WorkerCount>5</WorkerCount>
    <MaxQueueSize>100</MaxQueueSize>
    <Jobs>
        <Job Type="Prime" Payload="numbers:10_000,threads:3" Priority="1"/>
        <Job Type="IO" Payload="delay:1_000" Priority="3"/>
    </Jobs>
</SystemConfig>
