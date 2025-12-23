using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TestNamespace;


public class ClassA
{
    public int Id { get; set; }
    public string Name { get; set; }

    public void DoSomething() => Console.WriteLine("ClassA doing something");
}
