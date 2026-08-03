using System.Collections.Generic;

namespace bridge.native.javawrapper
{
    public class MethodSignature
    {
        public string rawSignature;
        public string jniMethodSignature;
        public string returnMethodType;
        public List<string> argsTypes;
    }
}
