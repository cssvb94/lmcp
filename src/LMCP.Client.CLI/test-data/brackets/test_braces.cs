using System;
using System.Collections.Generic;
using System.Linq;

namespace Test
{
    public class TestClass<T> where T : class, new()
    {
        private Dictionary<string, List<HashSet<int>>> complexData;

        public TestClass()
        {
            complexData = new Dictionary<string, List<HashSet<int>>>();
        }

        public void Method()
        {
            Console.WriteLine("Hello");
            // missing }

        public void ComplexMethod<U>(IEnumerable<U> items) where U : struct
        {
            var query = from item in items
                       where item != null
                       select new { Value = item, Hash = item.GetHashCode() };

            string interpolated = $"Result: {query.Count()} items, first: {query.FirstOrDefault()?.Value}";
            string verbatim = @"This is a verbatim string with { braces } that should be ignored";

            if (complexData.TryGetValue("test", out var list))
            {
                foreach (var set in list)
                {
                    Console.WriteLine($"Set has {set.Count} items");
                }
            }

            // Nested generics and LINQ
            var nested = complexData
                .SelectMany(kvp => kvp.Value)
                .SelectMany(set => set)
                .Where(x => x > 0)
                .Distinct()
                .ToList();

            // Lambda expressions with braces
            Func<int, bool> predicate = x => {
                if (x > 0) {
                    return true;
                } else {
                    return false;
                }
            };

            // Preprocessor directives
#if DEBUG
            Console.WriteLine("Debug mode");
#endif

            // Array initializers
            int[] numbers = { 1, 2, 3, 4, 5 };
            var matrix = new int[,] { { 1, 2 }, { 3, 4 } };

            // Object initializers
            var obj = new {
                Name = "Test",
                Values = new List<int> { 1, 2, 3 }
            };

            // Switch expressions (C# 8+)
            var result = obj.Name switch {
                "Test" => "Found",
                _ => "Not found"
            };

            // Pattern matching
            if (obj is { Name: "Test", Values.Count: > 0 }) {
                Console.WriteLine("Pattern matched");
            }

            // Unbalanced: missing closing brace for namespace
        }
    }