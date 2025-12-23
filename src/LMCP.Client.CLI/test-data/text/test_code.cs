using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TextAnalysis.Sample
{
    /// <summary>
    /// Sample C# class for text analysis testing
    /// </summary>
    public class SampleClass<T> where T : class, new()
    {
        private readonly Dictionary<string, List<int>> _data;
        private const string CONSTANT_VALUE = "Test Constant";

        public SampleClass()
        {
            _data = new Dictionary<string, List<int>>();
        }

        /// <summary>
        /// Processes data asynchronously
        /// </summary>
        public async Task ProcessDataAsync(IEnumerable<T> items)
        {
            var processedItems = new List<T>();

            foreach (var item in items.Where(x => x != null))
            {
                if (await ValidateItemAsync(item))
                {
                    processedItems.Add(item);
                    _data["processed"] = _data.GetValueOrDefault("processed", new List<int>());
                    _data["processed"].Add(processedItems.Count);
                }
            }

            Console.WriteLine($"Processed {processedItems.Count} items successfully");
        }

        private async Task<bool> ValidateItemAsync(T item)
        {
            // Simulate async validation
            await Task.Delay(10);
            return item != null;
        }

        /// <summary>
        /// Gets statistics about processed data
        /// </summary>
        public (int TotalItems, int Categories, double AveragePerCategory) GetStatistics()
        {
            var totalItems = _data.Values.Sum(list => list.Count);
            var categories = _data.Count;
            var averagePerCategory = categories > 0 ? (double)totalItems / categories : 0;

            return (totalItems, categories, averagePerCategory);
        }

        // LINQ query examples
        public IEnumerable<string> GetTopCategories(int topCount)
        {
            return _data
                .OrderByDescending(kvp => kvp.Value.Count)
                .Take(topCount)
                .Select(kvp => kvp.Key);
        }

        // Pattern matching example
        public string ClassifyItem(T item) => item switch
        {
            null => "Null",
            _ when item.GetType().IsClass => "ReferenceType",
            _ => "Unknown"
        };

        // Generic method with constraints
        public TResult Transform<TSource, TResult>(TSource source, Func<TSource, TResult> transformer)
            where TSource : class
            where TResult : class, new()
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (transformer == null) throw new ArgumentNullException(nameof(transformer));

            return transformer(source);
        }
    }

    public static class ExtensionMethods
    {
        public static bool IsValid<T>(this T item) where T : class
        {
            return item != null && item.GetType().IsClass;
        }

        public static async Task<IEnumerable<T>> ProcessBatchAsync<T>(
            this IEnumerable<T> items,
            Func<T, Task<bool>> processor,
            int batchSize = 10)
        {
            var results = new List<T>();

            foreach (var batch in items.Chunk(batchSize))
            {
                var tasks = batch.Select(processor);
                var validationResults = await Task.WhenAll(tasks);

                results.AddRange(batch.Where((item, index) => validationResults[index]));
            }

            return results;
        }
    }
}