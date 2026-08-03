using System;

namespace util
{
    public class TextUtil
    {
        public static string[] SplitText(string inputText, string splitSeparator, StringSplitOptions stringSplitOptions)
        {
            return SplitText(inputText, stringSplitOptions, splitSeparator);
        }
        public static string[] SplitText(string inputText,  StringSplitOptions stringSplitOptions, params string[] splitSeparator)
        {
            try
            {
                var splitText = inputText.Split(splitSeparator, stringSplitOptions);
                return splitText;
            }
            catch { return new string[0]; }
        }
    }
}