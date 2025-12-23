// This has { in comment }
public class Test {
    // { ignore }
    public void Method() {
        string s = "{ ignore in string }";
        if (true) { }  // Balanced
    }
}