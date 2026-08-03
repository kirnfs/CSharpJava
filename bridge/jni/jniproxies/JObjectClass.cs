using System;

namespace DarkNotes.CoreClassProxies
{
	internal class JObjectClass
	{
		private readonly JniWrapper _vm;
		private readonly IntPtr _class;
		private readonly IntPtr _getClassMethod;
		private readonly IntPtr _toStringMethod;

		public JObjectClass(JniWrapper vm)
		{
			_vm = vm;
			_class = vm.FindClass("java/lang/Object");
			_getClassMethod = _vm.GetMethodID(_class, "getClass", "()Ljava/lang/Class;");
			_toStringMethod = _vm.GetMethodID(_class, "toString", "()Ljava/lang/String;");
		}

		public IntPtr GetClass(IntPtr objectPtr)
		{
			return _vm.CallObjectMethod(objectPtr, _getClassMethod);
		}

		public string ToString(IntPtr objectPtr)
		{
			IntPtr stringPtr = _vm.CallObjectMethod(objectPtr, _toStringMethod);
			return stringPtr == IntPtr.Zero ? "" : _vm.GetString(stringPtr);
		}

        public static object GetObjectVal(JniWrapper vm, IntPtr objectPtr)
        {
			var ptrObjClass = vm.GetObjectClass(objectPtr);
			if (ptrObjClass == IntPtr.Zero) { return null; }
			IntPtr toStringMethIdPtr = vm.GetMethodID(ptrObjClass, "toString", "()Ljava/lang/String;");
            IntPtr stringPtr = vm.CallObjectMethod(objectPtr, toStringMethIdPtr);
            if (stringPtr == IntPtr.Zero) { return null; }
            var resultStr = vm.GetString(stringPtr);
            vm.DeleteLocalReference(ptrObjClass);
			vm.DeleteLocalReference(objectPtr);
            vm.DeleteLocalReference(stringPtr);
            return resultStr;
        }

        public static string GetObjectClassName(JniWrapper vm, IntPtr objectPtr)
        {
            var classPtr = vm.GetObjectClass(objectPtr);
            if (classPtr == IntPtr.Zero) { return null; }
            var _classClass = vm.FindClass("java/lang/Class");
            var getNamePtr = vm.GetMethodID(_classClass, "getName", "()Ljava/lang/String;");
            IntPtr classNamePtr = vm.CallObjectMethod(classPtr, getNamePtr);
            if (classNamePtr == IntPtr.Zero) { return null; }
            var className = vm.GetString(classNamePtr);
            vm.DeleteLocalReference(getNamePtr);
            vm.DeleteLocalReference(_classClass);
            vm.DeleteLocalReference(objectPtr);
            vm.DeleteLocalReference(classNamePtr);
            return className;
        }    
    }
}
