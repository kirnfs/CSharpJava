using bridge.native.jvmwrapper;
using System.Reflection;

namespace CSharpJava.bridge
{
    //This is a proxy class linking C# method and Java method
    public class ProxyJavaExample
    {
        //Full address to the java class
        private const string classJavaPath = "org/example/JavaExample";

        //The name of the C# method must exactly match the name of Java method
        public static string getJavaString(string inputString)
        {
            return JVM.CallJavaStaticMethod(classJavaPath, MethodBase.GetCurrentMethod(), inputString);
        }

        //The name of the C# method must exactly match the name of Java method
        public static string[] getJavaArrayString()
        {
            return JVM.CallJavaStaticMethod(classJavaPath, MethodBase.GetCurrentMethod());
        }

        //The name of the C# method must exactly match the name of Java method
        public static object getJavaObject()
        {
            return JVM.CallJavaStaticMethod(classJavaPath, MethodBase.GetCurrentMethod());
        }
    }
}
