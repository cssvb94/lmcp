using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TestNamespace;


public class ClassC
{
    public List<string> Items { get; set; } = new();

    public void AddItem(string item) => Items.Add(item);

    public int Count => Items.Count;
}