using System.IO;
using DarkNotes;
using System.Reflection;
using System;
using System.Collections.Generic;
using System.Linq;
using DarkNotes.JniInterface;
using System.Collections.Concurrent;
using util;
using bridge.native.javawrapper;
using System.Diagnostics;
using System.Windows.Forms;
using DarkNotes.CoreClassProxies;

namespace bridge.native.jvmwrapper
{
    public class JVM
    {
        #region Vars
        private const bool reuseVM = false;
        private static dynamic javaVM;
        private static dynamic javaVMWrapper;
        private static ConcurrentDictionary<string, IntPtr> vmCache = new ConcurrentDictionary<string, IntPtr>();
        #endregion

        #region VMCache
        private static void CacheAddItem(string itemName, IntPtr intPtr) 
        {
            IntPtr outData;
            if (vmCache.ContainsKey(itemName))
            {
                vmCache.TryRemove(itemName, out outData);
            }
            vmCache.TryAdd(itemName, intPtr);
        }

        private static IntPtr CacheGetItem(string itemName)
        {
            IntPtr outVal = IntPtr.Zero;
            vmCache.TryGetValue(itemName, out outVal);
            return outVal;
        }

        public static void CacheClear()
        {
            vmCache.Clear();
        }

        #endregion

        #region JavaVM
        public static void StartJavaVM(string javaJarsDirectory) 
        {
            var javaJdkJreFolder = SearchDefaultJavaJdkJreFolder();
            StartJavaVM(javaJdkJreFolder, javaJarsDirectory);
        }

        public static void StartJavaVM(string javaJdkJreFolder, string javaJarsDirectory)
        {
            string jvmDllPath = GetJvmDllPath(javaJdkJreFolder);
            try
            {
                var javaJarsPath = GetJavaClassPath(javaJarsDirectory);
                var jvmOptions = new[]
                {
                    JavaOption.DefineProperty("-Xms128m"), //-Xms64m //-Xms256m //Minimum allocated memory size for jvm heap
                    //JavaOption.DefineProperty("-XX:+AlwaysPreTouch"), //Immediately allocates the physical size for xms memory
                    JavaOption.DefineProperty("-Xmx2g"), //-Xmx768m //-Xmx3g //-Xmx3200m //Maximum amount of allocated memory for jvm heap
                    JavaOption.DefineProperty("-XX:+UseG1GC"), //-XX:+UseG1GC //-XX:+UseParallelGC //-XX:+UseSerialGC //Type of GarbageCollector
                    JavaOption.DefineProperty("-XX:MaxGCPauseMillis", "20"),
                    JavaOption.DefineProperty("-XX:InitiatingHeapOccupancyPercent", "35"),
                    JavaOption.DefineProperty("-XX:+ExplicitGCInvokesConcurrent"),
                    JavaOption.DefineProperty("-Djava.awt.headless", "true"),
                    JavaOption.DefineProperty("-Djava.class.path", javaJarsPath)
                };
                javaVM = JniVmWrapper.CreateVm(jvmDllPath, reuseVM, jvmOptions);
                javaVM.ImportPackage("java.lang");
                javaVM.ImportPackage("java.util");
                javaVMWrapper = javaVM._jniWrapper;
            }
            catch (Exception exc)
            {
                string errMsg = "Couldn't launch JavaVM\r\n" + exc.Message;
                throw new Exception(errMsg);
            }
        }

        public static string GetJavaClassPath(string javaJarsDirectory) 
        {
            var javaJarsPath = "";
            foreach (var jarLib in Directory.GetFiles(javaJarsDirectory, "*.jar"))
            {
                javaJarsPath += jarLib + ";";
            }
            return javaJarsPath;
        }

        public static void CloseVM() 
        {
            javaVM.DetachThread();
            javaVM.Dispose();
        }

        public static string GetJvmDllPath(string javaJdkJreDirPath)
        {
            string jvmDllPathClient = javaJdkJreDirPath + "\\bin\\client\\jvm.dll";
            string jvmDllPathServer = javaJdkJreDirPath + "\\bin\\server\\jvm.dll";
            if (File.Exists(jvmDllPathClient)) { return jvmDllPathClient; }
            if (File.Exists(jvmDllPathServer)) { return jvmDllPathServer; }
            throw new Exception("Not found jvm.dll in folder bin\\client or bin\\server by path: " + javaJdkJreDirPath);
        }

        public static string SearchDefaultJavaJdkJreFolder()
        {
            var javaJdkJrePath = SearchJavaJdkJrePath(Application.StartupPath);
            if (javaJdkJrePath != null)
            {
                if (CheckJdkJreFolderIsValid(javaJdkJrePath)) { return javaJdkJrePath; }
                return null;
            }
            else
            {
                string programFilePath = "C:\\Program Files\\java\\";
                var searchJreJdkInProgFiles = SearchJavaJdkJrePath(programFilePath);
                if (searchJreJdkInProgFiles != null)
                {
                    if (CheckJdkJreFolderIsValid(searchJreJdkInProgFiles)) { return searchJreJdkInProgFiles; }
                    return null;
                }
                return null;
            }
        }

        private static string SearchJavaJdkJrePath(string javaJdkJreDirPath)
        {
            try
            {
                int versionInt;
                var filesPath = Directory.GetFiles(javaJdkJreDirPath, "java.exe", SearchOption.AllDirectories).ToList();
                foreach (var javaFilePath in filesPath)
                {
                    try
                    {
                        var versionInfo = FileVersionInfo.GetVersionInfo(javaFilePath);
                        string version = versionInfo.FileVersion;
                        version = version.Substring(0, version.IndexOf('.'));
                        int.TryParse(version, out versionInt);
                        if (versionInt >= 11)
                        {
                            var startFolder = javaFilePath.Replace("\\bin\\java.exe", "");
                            return startFolder;
                        }
                    }
                    catch { return null; }
                }
                return null;
            }
            catch { return null; }
        }

        public static bool CheckJdkJreFolderIsValid(string javaJdkJreDirPath)
        {
            if (!CheckJavaJdkJrePath(javaJdkJreDirPath)) { throw new Exception("Couldn't identify Java JRE/JDK version in the folder: " + javaJdkJreDirPath); }
            if (!CheckJvmDllPath(javaJdkJreDirPath)) { throw new Exception("Couldn't find jvm.dll file in the subfolders of the folder: " + javaJdkJreDirPath);}
            return true;
        }

        private static bool CheckJavaJdkJrePath(string javaJdkJreDirPath)
        {
            try
            {
                int versionInt;
                var filesPath = Directory.GetFiles(javaJdkJreDirPath, "java.exe", SearchOption.AllDirectories).ToList();
                foreach (var javaFilePath in filesPath)
                {
                    try
                    {
                        var versionInfo = FileVersionInfo.GetVersionInfo(javaFilePath);
                        string version = versionInfo.FileVersion;
                        version = version.Substring(0, version.IndexOf('.'));
                        int.TryParse(version, out versionInt);
                        if (versionInt >= 11)
                        {
                            var startFolder = javaFilePath.Replace("\\bin\\java.exe", "");
                            return true;
                        }
                    }
                    catch { return false; }
                }
                return false;
            }
            catch { return false; }
        }

        public static bool CheckJvmDllPath(string javaJdkJreDirPath)
        {
            string jvmDllPathClient = javaJdkJreDirPath + "\\bin\\client\\jvm.dll";
            string jvmDllPathServer = javaJdkJreDirPath + "\\bin\\server\\jvm.dll";
            if (File.Exists(jvmDllPathClient))
            {
                return true;
            }
            if (File.Exists(jvmDllPathServer))
            {
                return true;
            }
            return false;
        }
        #endregion

        #region Methods
        public static dynamic CallJavaStaticMethod(string javaClassPath, MethodBase reflectionMethodData, params object[] inputParams)
        {
            var methodSignature = GetJavaMethodSignature(reflectionMethodData.ToString());
            var methodPtr = GetStaticMethodID(javaClassPath, reflectionMethodData.Name, methodSignature.jniMethodSignature);
            var inputValues = CreateInputValues(methodSignature.argsTypes, inputParams);
            try
            {
                //Processing the return value
                switch (methodSignature.returnMethodType)
                {
                    case "VOID":
                      CallStaticVoidMethod(javaClassPath, methodPtr, inputValues);
                      return "VOID_METHOD";
                    case "STRING":
                      IntPtr stringPtr = CallStaticStringMethod(javaClassPath, methodPtr, inputValues);
                      return GetStringFromPointer(stringPtr);
                    case "BOOL":
                      return CallStaticBooleanMethod(javaClassPath, methodPtr, inputValues);
                    case "INT":
                      return CallStaticIntMethod(javaClassPath, methodPtr, inputValues);
                    case "LONG":
                      return CallStaticLongMethod(javaClassPath, methodPtr, inputValues);
                    case "ARRAY_STRING":
                      IntPtr arrayStrPtr = CallStaticArrayObjectMethod(javaClassPath, methodPtr, inputValues);
                      return GetStringArray(arrayStrPtr);
                    case "ARRAY_OBJECT":
                      IntPtr arrayObjPtr = CallStaticArrayObjectMethod(javaClassPath, methodPtr, inputValues);
                      return GetObjectArray(arrayObjPtr);
                    case "LIST_STRING":
                      IntPtr arrayObjectsPtr = CallStaticArrayObjectMethod(javaClassPath, methodPtr, inputValues);
                      return GetListString(arrayObjectsPtr);
                    case "LIST_OBJECT":
                      IntPtr arrayListObjectsPtr = CallStaticArrayObjectMethod(javaClassPath, methodPtr, inputValues);
                      return GetListObject(arrayListObjectsPtr);
                    case "ARRAY_BYTES":
                      IntPtr arrayBytesPtr = CallStaticArrayByteMethod(javaClassPath, methodPtr, inputValues);
                      return GetBytesArray(arrayBytesPtr);
                    case "ARRAY_ARRAY_BYTES":
                      IntPtr arrayArrayBytesPtr = CallStaticArrayObjectMethod(javaClassPath, methodPtr, inputValues);
                      return GetArrayBytesArray(arrayArrayBytesPtr);
                    case "OBJECT":
                      IntPtr objectPtr = CallStaticObjectMethod(javaClassPath, methodPtr, inputValues);
                      object objVal = JObjectClass.GetObjectVal(javaVMWrapper, objectPtr);
                      return objVal;
                    default: throw new Exception("The return value type is not specified: " + methodSignature.returnMethodType);
                }
            }
            catch { throw new Exception("Failed to call a static method " + reflectionMethodData.Name); }
            finally
            {
                for (int i = 0; i < methodSignature.argsTypes.Count; i++)
                {
                    if (methodSignature.argsTypes[i].Equals("System.String") || methodSignature.argsTypes[i].Contains("System.Collections.Generic.Dictionary"))
                    {
                        try
                        {
                            javaVMWrapper.DeleteLocalReference(new IntPtr(inputValues[i].ToInt64()));
                        }
                        catch { }
                    }
                }
                Array.Clear(inputValues, 0, inputValues.Length); inputValues = null;
            }
        }

        private static MethodSignature GetJavaMethodSignature(string sharpMethodSignature)
        {
            //Example - "(Ljava/util/Properties;)Ljava/lang/String;"
            MethodSignature methodSig = new MethodSignature();
            methodSig.rawSignature = sharpMethodSignature;
            string finalSignature = "(";
            string returnType = sharpMethodSignature.Substring(0, sharpMethodSignature.IndexOf(" "));
            var start = sharpMethodSignature.IndexOf("(");
            string inputType = sharpMethodSignature.Substring(start + 1);
            inputType = inputType.Substring(0, inputType.Length - 1);

            #region InputTypes
            var split = TextUtil.SplitText(inputType, ", ", StringSplitOptions.RemoveEmptyEntries);
            methodSig.argsTypes = split.ToList();
            foreach (var item in split)
            {
                //string
                if (item.Equals("System.String"))
                {
                    finalSignature += "Ljava/lang/String;";
                    continue;
                }
                //bool
                if (item.Equals("Boolean"))
                {
                    finalSignature += "Z";
                    continue;
                }
                //int
                if (item.Equals("Int32"))
                {
                    finalSignature += "I";
                    continue;
                }
                //long
                if (item.Equals("Int64"))
                {
                    finalSignature += "J";
                    continue;
                }
                //Properties
                if (item.Equals("System.Collections.Generic.Dictionary`2[System.String,System.String]"))
                {
                    finalSignature += "Ljava/util/Properties;";
                    continue;
                }
            }
            finalSignature += ")";
            #endregion
            #region ReturnType
            if (returnType.Equals("Void"))
            {
                finalSignature += "V";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "VOID";
                return methodSig;
            }
            if (returnType.Equals("System.String"))
            {
                finalSignature += "Ljava/lang/String;";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "STRING";
                return methodSig;
            }
            if (returnType.Equals("Boolean"))
            {
                finalSignature += "Z";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "BOOL";
                return methodSig;
            }
            if (returnType.Equals("Int32"))
            {
                finalSignature += "I";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "INT";
                return methodSig;
            }
            if (returnType.Equals("Int64"))
            {
                finalSignature += "J";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "LONG";
                return methodSig;
            }
            if (returnType.Equals("System.Collections.Generic.List`1[System.String]"))
            {
                finalSignature += "[Ljava/lang/String;";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "LIST_STRING";
                return methodSig;
            }
            if (returnType.Equals("System.Collections.Generic.List`1[System.Object]"))
            {
                finalSignature += "[Ljava/lang/String;";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "LIST_OBJECT";
                return methodSig;
            }
            if (returnType.Equals("System.String[]"))
            {
                finalSignature += "[Ljava/lang/String;";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "ARRAY_STRING";
                return methodSig;
            }
            if (returnType.Equals("System.Object[]"))
            {
                finalSignature += "[Ljava/lang/Object;";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "ARRAY_OBJECT";
                return methodSig;
            }
            if (returnType.Equals("System.Object"))
            {
                finalSignature += "Ljava/lang/Object;";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "OBJECT";
                return methodSig;
            }
            if (returnType.Equals("Byte[]"))
            {
                finalSignature += "[B";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "ARRAY_BYTES";
                return methodSig;
            }
            if (returnType.Equals("System.Collections.Generic.List`1[System.Byte[]]"))
            {
                finalSignature += "[Ljava/lang/Object;";
                methodSig.jniMethodSignature = finalSignature;
                methodSig.returnMethodType = "ARRAY_ARRAY_BYTES";
                return methodSig;
            }
            return methodSig;
            #endregion
        }

        private static IntPtr FindClassPtr(string classJavaPath)
        {
            IntPtr classPtrFind = CacheGetItem(classJavaPath);
            if(classPtrFind == IntPtr.Zero) 
            {
                try 
                { 
                    classPtrFind = javaVMWrapper.FindClass(classJavaPath); 
                }
                catch 
                {
                  throw new Exception("Not found java proxy class: " + classJavaPath);
                }
                CacheAddItem(classJavaPath, classPtrFind);
            }
            return classPtrFind;
        }

        private static IntPtr GetStaticMethodID(string javaClassPath, string methodName, string methodSignature)
        {
            var methodFullName = javaClassPath + "_" + methodName + "_" + methodSignature;
            IntPtr methodPtr = CacheGetItem(methodFullName);
            if (methodPtr == IntPtr.Zero)
            {
                var classPtr = FindClassPtr(javaClassPath);
                try 
                {
                    methodPtr = javaVMWrapper.GetStaticMethodID(classPtr, methodName, methodSignature);
                } 
                catch 
                {
                    throw new Exception ("Couldn't find the method " + methodName + "\r\n Class: " + javaClassPath + "\r\n Signature: " + methodSignature);
                }
                CacheAddItem(methodFullName, methodPtr); 
            }
            return methodPtr;
        }

        private static IntPtr CallStaticStringMethod(string javaClassPath, IntPtr methodId, JValue[] inputValue)
        {
            var classPtr = FindClassPtr(javaClassPath);
            var ans = javaVMWrapper.CallStaticObjectMethod(classPtr, methodId, inputValue);
            return ans;
        }

        private static IntPtr CallStaticArrayObjectMethod(string javaClassPath, IntPtr methodId, JValue[] inputValue)
        {
            var classPtr = FindClassPtr(javaClassPath);
            var ans = javaVMWrapper.CallStaticObjectMethod(classPtr, methodId, inputValue);
            return ans;
        }

        private static IntPtr CallStaticObjectMethod(string javaClassPath, IntPtr methodId, JValue[] inputValue)
        {
            var classPtr = FindClassPtr(javaClassPath);
            var ans = javaVMWrapper.CallStaticObjectMethod(classPtr, methodId, inputValue);
            return ans;
        }

        private static IntPtr CallStaticArrayByteMethod(string javaClassPath, IntPtr methodId, JValue[] inputValue)
        {
            var classPtr = FindClassPtr(javaClassPath);
            var ans = javaVMWrapper.CallStaticObjectMethod(classPtr, methodId, inputValue);
            return ans;
        }

        private static bool CallStaticBooleanMethod(string javaClassPath, IntPtr methodId, JValue[] inputValue)
        {
            var ans = javaVMWrapper.CallStaticBooleanMethod(FindClassPtr(javaClassPath), methodId, inputValue);
            return ans;
        }

        private static int CallStaticIntMethod(string javaClassPath, IntPtr methodId, JValue[] inputValue)
        {
            var ans = javaVMWrapper.CallStaticIntMethod(FindClassPtr(javaClassPath), methodId, inputValue);
            return ans;
        }

        private static long CallStaticLongMethod(string javaClassPath, IntPtr methodId, JValue[] inputValue)
        {
            var ans = javaVMWrapper.CallStaticLongMethod(FindClassPtr(javaClassPath), methodId, inputValue);
            return ans;
        }

        private static void CallStaticVoidMethod(string javaClassPath, IntPtr methodId, JValue[] inputValue)
        {
            javaVMWrapper.CallStaticVoidMethod(FindClassPtr(javaClassPath), methodId, inputValue);
        }
    
        private static IntPtr GetStringPointer(string inputString)
        {
            dynamic dynString = javaVM.String.@new(inputString);
            IntPtr stringPoint = dynString.Pointer;
            return stringPoint;
        }

        private static string GetStringFromPointer(IntPtr stringPtr)
        {
            if (stringPtr == IntPtr.Zero) { return null; }
            return javaVMWrapper.GetString(stringPtr);
        }

        private static List<string> GetListString(IntPtr arrayStringsPtr)
        {
            if (arrayStringsPtr == IntPtr.Zero) { return null; }
            IntPtr[] arrayPtrs = javaVMWrapper.GetArray(arrayStringsPtr);
            List<string> list = new List<string>(arrayPtrs.Length);
            string bufStr = "";
            foreach (var itemPtr in arrayPtrs)
            {
                bufStr = GetStringFromPointer(itemPtr);
                list.Add(bufStr);
                //javaVMWrapper.DeleteLocalReference(itemPtr);
            }
            bufStr = ""; bufStr = null;
            javaVMWrapper.DeleteLocalReference(arrayStringsPtr);
            return list;
        }

        private static List<object> GetListObject(IntPtr arrayStringsPtr)
        {
            if (arrayStringsPtr == IntPtr.Zero) { return null; }
            IntPtr[] arrayPtrs = javaVMWrapper.GetArray(arrayStringsPtr);
            List<object> list = new List<object>(arrayPtrs.Length);
            string bufStr = "";
            foreach (var itemPtr in arrayPtrs)
            {
                    bufStr = GetStringFromPointer(itemPtr);
                    list.Add(bufStr);
            }
            bufStr = ""; bufStr = null;
            javaVMWrapper.DeleteLocalReference(arrayStringsPtr);
            Array.Clear(arrayPtrs, 0, arrayPtrs.Length); arrayPtrs = null;
            return list;
        }

        private static string[] GetStringArray(IntPtr arrayStringsPtr)
        {
            if (arrayStringsPtr == IntPtr.Zero) { return null; }
            IntPtr[] arrayPtrs = javaVMWrapper.GetArray(arrayStringsPtr);
            var array = new string[arrayPtrs.Length];
            for (int i = 0; i < arrayPtrs.Length; i++)
            {
                array[i] = GetStringFromPointer(arrayPtrs[i]);
            }
            javaVMWrapper.DeleteLocalReference(arrayStringsPtr);
            return array;
        }

        private static object[] GetObjectArray(IntPtr arrayObjectsPtr)
        {
            if (arrayObjectsPtr == IntPtr.Zero) { return null; }
            IntPtr[] arrayPtrs = javaVMWrapper.GetArray(arrayObjectsPtr);
            var array = new object[arrayPtrs.Length];
            for (int i = 0; i < arrayPtrs.Length; i++)
            {
                array[i] = GetStringFromPointer(arrayPtrs[i]);
                javaVMWrapper.DeleteLocalReference(arrayPtrs[i]);
            }
            javaVMWrapper.DeleteLocalReference(arrayObjectsPtr);
            return array;
        }

        private static byte[] GetBytesArray(IntPtr arrayBytePtr)
        {
            if (arrayBytePtr == IntPtr.Zero) { return null; }
            byte[] arrayPtrs = javaVMWrapper.GetByteArray(arrayBytePtr);
            return arrayPtrs;
        }

        private static List<byte[]> GetArrayBytesArray(IntPtr arrayBytePtr)
        {
            if (arrayBytePtr == IntPtr.Zero) { return null; }
            List<byte[]> arrayPtrs = javaVMWrapper.GetArrayOfByteArray(arrayBytePtr);
            return arrayPtrs;
        }

        private static JValue[] CreateInputValues(List<string> argsTypes, params object[] inputValue)
        {
            if (inputValue == null) { return new JValue[] { }; }
            if (inputValue.Length != argsTypes.Count) { string errMsg = "The number of input values in CreateInputValues did not match the number of types"; throw new Exception(errMsg); }

            JValue[] jVal = new JValue[inputValue.Length];

            for (int i = 0; i < inputValue.Length; i++)
            {
                switch (argsTypes[i])
                {
                    case "System.Collections.Generic.Dictionary`2[System.String,System.String]":
                        var dictionary = (Dictionary<string, string>)inputValue[i];
                        jVal[i] = new JValue(CreateJavaPropsPointer(dictionary));
                        break;

                    case "Int32":
                        var intVal = Int32.Parse(inputValue[i].ToString());
                        jVal[i] = new JValue(intVal);
                        break;

                    case "Int64":
                        var longVal = Int64.Parse(inputValue[i].ToString());
                        jVal[i] = new JValue(longVal);
                        break;

                    case "Boolean":
                        bool boolVal = Boolean.Parse(inputValue[i].ToString());
                        jVal[i] = new JValue(boolVal);
                        break;

                    case "System.String":
                        IntPtr stringPtr = javaVMWrapper.NewString(inputValue[i].ToString()); //NewStringUTF(inputValue[i].ToString());
                        jVal[i] = new JValue(stringPtr);
                        break;
                }
            }
            return jVal;
        }

        public static IntPtr CreateJavaPropsPointer(Dictionary<string, string> propsDict)
        {
            try
            {
                dynamic props = JVM.javaVM.Properties.@new();
                foreach (var item in propsDict)
                {
                    props.put(item.Key, item.Value);
                }
                return props.Pointer;
            }
            catch (Exception exc) 
            {
                throw new Exception("Critical JVM error when creating properties", exc);
            }
        }
        #endregion
    }
}
