using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using UnusedCodeAnalyzer.Core.Interfaces;
using UnusedCodeAnalyzer.Common.Logging;

namespace UnusedCodeAnalyzer.Core.Services.Analysis;

/// <summary>
/// Service for processing large collections of items in batches to optimize performance and memory usage.
/// </summary>
public class BatchProcessor : IBatchProcessor
{
    private readonly ILogger<BatchProcessor> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BatchProcessor"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    public BatchProcessor(ILogger<BatchProcessor> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets or sets the default batch size.
    /// </summary>
    public int DefaultBatchSize { get; set; } = 100;

    /// <summary>
    /// Gets or sets the maximum degree of parallelism.
    /// </summary>
    public int MaxDegreeOfParallelism { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// Processes items in batches with parallel execution.
    /// </summary>
    /// <typeparam name="T">The type of items to process.</typeparam>
    /// <typeparam name="TResult">The type of result produced.</typeparam>
    /// <param name="items">The items to process.</param>
    /// <param name="processor">The function to process each item.</param>
    /// <param name="batchSize">The batch size to use.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the processing operation and contains the results.</returns>
    public async Task<IEnumerable<TResult>> ProcessInBatchesAsync<T, TResult>(
        IEnumerable<T> items,
        Func<T, Task<TResult>> processor,
        int? batchSize = null,
        CancellationToken cancellationToken = default)
    {
        if (items == null)
        {
            throw new ArgumentNullException(nameof(items));
        }

        if (processor == null)
        {
            throw new ArgumentNullException(nameof(processor));
        }

        var actualBatchSize = batchSize ?? DefaultBatchSize;
        var itemsList = items.ToList();

        _logger.LogDebug(
            "Processing {ItemCount} items in batches of {BatchSize}",
            itemsList.Count,
            actualBatchSize);

        if (itemsList.Count == 0)
        {
            return Enumerable.Empty<TResult>();
        }

        try
        {
            var results = new ConcurrentBag<TResult>();

            // Create batches
            var batches = itemsList
                .Select((item, index) => new { Item = item, Index = index })
                .GroupBy(x => x.Index / actualBatchSize)
                .Select(g => g.Select(x => x.Item).ToList())
                .ToList();

            _logger.LogDebug("Created {BatchCount} batches for processing", batches.Count);

            // Process batches in parallel
            var semaphore = new SemaphoreSlim(MaxDegreeOfParallelism, MaxDegreeOfParallelism);
            var batchTasks = batches.Select(async batch =>
            {
                await semaphore.WaitAsync(cancellationToken);
                try
                {
                    var batchResults = new List<TResult>();

                    // Process items within a batch sequentially to avoid overwhelming resources
                    foreach (var item in batch)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            break;
                        }

                        try
                        {
                            var result = await processor(item);
                            batchResults.Add(result);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Error processing item in batch");
                            // Continue processing other items in the batch
                        }
                    }

                    // Add results to concurrent bag
                    foreach (var result in batchResults)
                    {
                        results.Add(result);
                    }

                    return batchResults.Count;
                }
                finally
                {
                    semaphore.Release();
                }
            });

            var batchCounts = await Task.WhenAll(batchTasks);
            var totalProcessed = batchCounts.Sum();

            _logger.LogDebug(
                "Completed batch processing: {TotalProcessed} items processed",
                totalProcessed);

            return results.ToList();
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Batch processing was cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during batch processing");
            throw;
        }
    }

    /// <summary>
    /// Processes items in batches with progress reporting.
    /// </summary>
    /// <typeparam name="T">The type of items to process.</typeparam>
    /// <typeparam name="TResult">The type of result produced.</typeparam>
    /// <param name="items">The items to process.</param>
    /// <param name="processor">The function to process each item.</param>
    /// <param name="progressReporter">The progress reporting function.</param>
    /// <param name="batchSize">The batch size to use.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the processing operation and contains the results.</returns>
    public async Task<IEnumerable<TResult>> ProcessInBatchesWithProgressAsync<T, TResult>(
        IEnumerable<T> items,
        Func<T, Task<TResult>> processor,
        Action<int, int> progressReporter,
        int? batchSize = null,
        CancellationToken cancellationToken = default)
    {
        if (items == null)
        {
            throw new ArgumentNullException(nameof(items));
        }

        if (processor == null)
        {
            throw new ArgumentNullException(nameof(processor));
        }

        if (progressReporter == null)
        {
            throw new ArgumentNullException(nameof(progressReporter));
        }

        var itemsList = items.ToList();
        var totalItems = itemsList.Count;
        var processedItems = 0;

        // Create a processor wrapper that reports progress
        Func<T, Task<TResult>> processorWithProgress = async item =>
        {
            try
            {
                var result = await processor(item);

                // Report progress
                var currentCount = Interlocked.Increment(ref processedItems);
                progressReporter(currentCount, totalItems);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error processing item");

                // Still report progress even on error
                var currentCount = Interlocked.Increment(ref processedItems);
                progressReporter(currentCount, totalItems);

                throw;
            }
        };

        return await ProcessInBatchesAsync(itemsList, processorWithProgress, batchSize, cancellationToken);
    }

    /// <summary>
    /// Processes batches of items with a custom batch processor function.
    /// </summary>
    /// <typeparam name="T">The type of items to process.</typeparam>
    /// <typeparam name="TResult">The type of result produced.</typeparam>
    /// <param name="items">The items to process.</param>
    /// <param name="batchProcessor">The function to process each batch.</param>
    /// <param name="batchSize">The batch size to use.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the processing operation and contains the results.</returns>
    public async Task<IEnumerable<TResult>> ProcessBatchesAsync<T, TResult>(
        IEnumerable<T> items,
        Func<IEnumerable<T>, Task<IEnumerable<TResult>>> batchProcessor,
        int? batchSize = null,
        CancellationToken cancellationToken = default)
    {
        if (items == null)
        {
            throw new ArgumentNullException(nameof(items));
        }

        if (batchProcessor == null)
        {
            throw new ArgumentNullException(nameof(batchProcessor));
        }

        var actualBatchSize = batchSize ?? DefaultBatchSize;
        var itemsList = items.ToList();

        _logger.LogDebug(
            "Processing {ItemCount} items using custom batch processor with batch size {BatchSize}",
            itemsList.Count,
            actualBatchSize);

        if (itemsList.Count == 0)
        {
            return Enumerable.Empty<TResult>();
        }

        try
        {
            // Create batches
            var batches = itemsList
                .Select((item, index) => new { Item = item, Index = index })
                .GroupBy(x => x.Index / actualBatchSize)
                .Select(g => g.Select(x => x.Item).ToList())
                .ToList();

            _logger.LogDebug("Created {BatchCount} batches for custom processing", batches.Count);

            // Process batches in parallel
            var semaphore = new SemaphoreSlim(MaxDegreeOfParallelism, MaxDegreeOfParallelism);
            var results = new ConcurrentBag<TResult>();
            var batchTasks = batches.Select(async batch =>
            {
                await semaphore.WaitAsync(cancellationToken);
                try
                {
                    var batchResults = await batchProcessor(batch);

                    // Add results to concurrent bag
                    foreach (var result in batchResults)
                    {
                        results.Add(result);
                    }

                    return batchResults.Count();
                }
                finally
                {
                    semaphore.Release();
                }
            });

            var batchCounts = await Task.WhenAll(batchTasks);
            var totalProcessed = batchCounts.Sum();

            _logger.LogDebug(
                "Completed custom batch processing: {TotalProcessed} items processed",
                totalProcessed);

            return results.ToList();
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Custom batch processing was cancelled");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during custom batch processing");
            throw;
        }
    }

    /// <summary>
    /// Creates optimized batch sizes based on system resources and item characteristics.
    /// </summary>
    /// <param name="itemCount">The total number of items to process.</param>
    /// <param name="estimatedItemSize">The estimated size of each item in bytes.</param>
    /// <param name="memoryLimitMb">The memory limit in megabytes.</param>
    /// <returns>An optimized batch size.</returns>
    public int CalculateOptimalBatchSize(
        int itemCount,
        int estimatedItemSize = 1024,
        int memoryLimitMb = 1024)
    {
        if (itemCount <= 0)
        {
            return DefaultBatchSize;
        }

        // Calculate memory-based batch size
        var memoryLimitBytes = memoryLimitMb * 1024 * 1024;
        var memoryBasedBatchSize = Math.Max(1, memoryLimitBytes / estimatedItemSize / 4); // Use 25% of memory limit

        // Calculate processor-based batch size
        var processorBasedBatchSize = Math.Max(1, itemCount / MaxDegreeOfParallelism);

        // Calculate count-based batch size (minimum 10 items, maximum 1000)
        var countBasedBatchSize = Math.Clamp(itemCount / 10, 10, 1000);

        // Return the minimum of all constraints
        var optimalBatchSize = Math.Min(
            Math.Min(memoryBasedBatchSize, processorBasedBatchSize),
            countBasedBatchSize);

        _logger.LogDebug(
            "Calculated optimal batch size: {OptimalBatchSize} (memory: {MemoryBatch}, processor: {ProcessorBatch}, count: {CountBatch})",
            optimalBatchSize,
            memoryBasedBatchSize,
            processorBasedBatchSize,
            countBasedBatchSize);

        return optimalBatchSize;
    }

    /// <summary>
    /// Estimates memory usage for batch processing.
    /// </summary>
    /// <param name="itemCount">The number of items to process.</param>
    /// <param name="estimatedItemSize">The estimated size of each item in bytes.</param>
    /// <param name="batchSize">The batch size to use.</param>
    /// <returns>Estimated memory usage in bytes.</returns>
    public long EstimateMemoryUsage(
        int itemCount,
        int estimatedItemSize = 1024,
        int? batchSize = null)
    {
        var actualBatchSize = batchSize ?? DefaultBatchSize;

        // Memory for concurrent batches (max degree of parallelism)
        var concurrentBatches = Math.Min(MaxDegreeOfParallelism, (itemCount + actualBatchSize - 1) / actualBatchSize);

        // Memory for items being processed
        var itemsMemory = concurrentBatches * actualBatchSize * estimatedItemSize;

        // Memory for results (assume similar size to items)
        var resultsMemory = itemsMemory;

        // Overhead for concurrent collections and other structures (estimated 20%)
        var overhead = (itemsMemory + resultsMemory) * 0.2;

        return (long)(itemsMemory + resultsMemory + overhead);
    }
}

/// <summary>
/// Interface for batch processing operations.
/// </summary>
public interface IBatchProcessor
{
    /// <summary>
    /// Gets or sets the default batch size.
    /// </summary>
    int DefaultBatchSize { get; set; }

    /// <summary>
    /// Gets or sets the maximum degree of parallelism.
    /// </summary>
    int MaxDegreeOfParallelism { get; set; }

    /// <summary>
    /// Processes items in batches with parallel execution.
    /// </summary>
    /// <typeparam name="T">The type of items to process.</typeparam>
    /// <typeparam name="TResult">The type of result produced.</typeparam>
    /// <param name="items">The items to process.</param>
    /// <param name="processor">The function to process each item.</param>
    /// <param name="batchSize">The batch size to use.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the processing operation and contains the results.</returns>
    Task<IEnumerable<TResult>> ProcessInBatchesAsync<T, TResult>(
        IEnumerable<T> items,
        Func<T, Task<TResult>> processor,
        int? batchSize = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes items in batches with progress reporting.
    /// </summary>
    /// <typeparam name="T">The type of items to process.</typeparam>
    /// <typeparam name="TResult">The type of result produced.</typeparam>
    /// <param name="items">The items to process.</param>
    /// <param name="processor">The function to process each item.</param>
    /// <param name="progressReporter">The progress reporting function.</param>
    /// <param name="batchSize">The batch size to use.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the processing operation and contains the results.</returns>
    Task<IEnumerable<TResult>> ProcessInBatchesWithProgressAsync<T, TResult>(
        IEnumerable<T> items,
        Func<T, Task<TResult>> processor,
        Action<int, int> progressReporter,
        int? batchSize = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Processes batches of items with a custom batch processor function.
    /// </summary>
    /// <typeparam name="T">The type of items to process.</typeparam>
    /// <typeparam name="TResult">The type of result produced.</typeparam>
    /// <param name="items">The items to process.</param>
    /// <param name="batchProcessor">The function to process each batch.</param>
    /// <param name="batchSize">The batch size to use.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the processing operation and contains the results.</returns>
    Task<IEnumerable<TResult>> ProcessBatchesAsync<T, TResult>(
        IEnumerable<T> items,
        Func<IEnumerable<T>, Task<IEnumerable<TResult>>> batchProcessor,
        int? batchSize = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates optimized batch sizes based on system resources and item characteristics.
    /// </summary>
    /// <param name="itemCount">The total number of items to process.</param>
    /// <param name="estimatedItemSize">The estimated size of each item in bytes.</param>
    /// <param name="memoryLimitMb">The memory limit in megabytes.</param>
    /// <returns>An optimized batch size.</returns>
    int CalculateOptimalBatchSize(int itemCount, int estimatedItemSize = 1024, int memoryLimitMb = 1024);

    /// <summary>
    /// Estimates memory usage for batch processing.
    /// </summary>
    /// <param name="itemCount">The number of items to process.</param>
    /// <param name="estimatedItemSize">The estimated size of each item in bytes.</param>
    /// <param name="batchSize">The batch size to use.</param>
    /// <returns>Estimated memory usage in bytes.</returns>
    long EstimateMemoryUsage(int itemCount, int estimatedItemSize = 1024, int? batchSize = null);
}