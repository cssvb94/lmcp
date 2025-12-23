using System;

namespace Test
{
    public class TestClass
    {
        public int SimpleMethod()
        {
            return 42;
        }
        
        public void ComplexMethod(int x, int y)
        {
            if (x > 0)
            {
                if (y > 0)
                {
                    Console.WriteLine("Both positive");
                }
            }
        }
    }
}
