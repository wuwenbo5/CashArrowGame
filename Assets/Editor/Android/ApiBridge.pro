# Unity invokes this method through JNI; retain it in minified release builds.
-keep class local.arrowlogic.replica.ApiBridge {
    public static java.lang.String getApiBaseUrl();
    public static java.lang.String getDeviceLocale();
    public static boolean isDebugPackage();
}
