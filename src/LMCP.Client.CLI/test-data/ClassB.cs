using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TestNamespace;


public class ClassB
{
    public decimal Amount { get; set; }
    public DateTime Created { get; set; }

    public bool IsValid() => Amount > 0;
}
