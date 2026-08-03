package org.example;

import java.util.ArrayList;
import java.util.List;

public class JavaExample {

    public static String getJavaString(String inputString){
        return "Hello from JAVA! You input string: " + inputString;
    }

    public static String[] getJavaArrayString(){
        String[] arrayTest = {"One", "Two", "Three"};
        return arrayTest;
    }

    public static Object getJavaObject(){
        List<String> list = new ArrayList<>();
        list.add("one");
        list.add("two");
        return list;
    }
}
