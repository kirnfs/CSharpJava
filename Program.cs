using bridge.native.jvmwrapper;
using CSharpJava.bridge;
using System.Windows.Forms;

namespace CSharpJava
{
    internal class Program
    {
        static void Main(string[] args)
        {
            //Specify the location path of the java jdk/jre folder (11+ version)
            var javaJdkOrJreFolder = "c:\\Downloads\\Java\\jdk11.0.2";

            //Specify the location path of java *.jar files
            //...\CSharpJava\bin\Debug\jlibs
            string javaJarsDirectory = Application.StartupPath + "\\" + "jlibs";

            //Run JVM (loading the jvm.dll into memory)
            //Using x64 version JDK and x64 C# Program
            JVM.StartJavaVM(javaJdkOrJreFolder, javaJarsDirectory);

            //Call Java method receiving and giving a string
            var resultString = ProxyJavaExample.getJavaString("TestInputString");

            //Call Java method receiving Array String
            var resultArrayString = ProxyJavaExample.getJavaArrayString();

            //Call Java method receiving Array Object
            var resultObject = ProxyJavaExample.getJavaObject();

            JVM.CloseVM();
        }
    }
}
