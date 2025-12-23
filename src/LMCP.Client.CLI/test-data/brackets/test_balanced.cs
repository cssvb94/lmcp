// This file contains various balanced bracket scenarios
// Comments with { braces } should be ignored
/* Multi-line comments with { balanced } braces */

/* Another comment with { nested { braces } } */

using System;
using System.Collections.Generic;
using System.Linq;

namespace BalancedBrackets.Test
{
    /// <summary>
    /// XML documentation comment with { braces } that should be ignored
    /// </summary>
    public class TestClass<T> where T : class, new()
    {
        private readonly Dictionary<string, List<int>> data;

        public TestClass()
        {
            data = new Dictionary<string, List<int>>();
        }

        /// <summary>
        /// Method with balanced brackets in documentation
        /// <example>
        /// { "key": "value" } - JSON in XML comment
        /// </example>
        /// </summary>
        public void Method()
        {
            // Single line comment with { braces }
            string regularString = "{ ignore in string }";
            string verbatim = @"{ ignore verbatim }";
            string interpolated = $"Value: {data.Count}";

            if (true) { }  // Simple balanced

            // Nested structures
            if (data.TryGetValue("test", out var list))
            {
                foreach (var item in list.Where(x => x > 0))
                {
                    Console.WriteLine(item);
                }
            }

            // Array and collection initializers
            int[] numbers = { 1, 2, 3, 4, 5 };
            var dict = new Dictionary<string, int> { ["key"] = 42 };
            var list2 = new List<int> { 1, 2, 3 };

            // LINQ expressions
            var query = from x in numbers
                       where x > 2
                       select x * 2;

            // Lambda expressions
            Func<int, bool> func = x => x > 0;
            Action action = () => { Console.WriteLine("test"); };

            // Switch statement
            var value = 5;
            switch (value)
            {
                case 1:
                    Console.WriteLine("one");
                    break;
                case 5:
                    Console.WriteLine("five");
                    break;
            }

            // Generic method calls
            var result = ProcessData<int>(numbers);

            // Object initializers
            var obj = new
            {
                Name = "Test",
                Values = new List<int> { 1, 2, 3 }
            };

            // Conditional expressions
            var ternary = true ? "yes" : "no";

            // Null conditional and coalescing
            var safe = obj?.Name ?? "default";

            // Pattern matching
            if (obj is { Name: "Test" })
            {
                Console.WriteLine("Matched");
            }
        }

        private TResult ProcessData<TResult>(IEnumerable<TResult> data)
        {
            return data.FirstOrDefault();
        }

        public void GenericMethod<U, V>(U input, V output)
            where U : class
            where V : struct
        {
            // Generic constraints and method body
            if (input != null)
            {
                Console.WriteLine($"Input: {input}, Output: {output}");
            }
        }
    }

    // Additional class for more scenarios
    public class NestedClass
    {
        public class InnerClass
        {
            public void InnerMethod()
            {
                var nested = new Dictionary<string, Dictionary<string, int>>
                {
                    ["outer"] = new Dictionary<string, int>
                    {
                        ["inner"] = 42
                    }
                };

                // Deep nesting
                if (nested.TryGetValue("outer", out var inner))
                {
                    if (inner.TryGetValue("inner", out var value))
                    {
                        Console.WriteLine(value);
                    }
                }
            }
        }
    }
}